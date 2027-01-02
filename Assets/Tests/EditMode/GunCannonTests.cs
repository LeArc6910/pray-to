using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // The gun's magazine and the cannon's shells (Docs/RangedExpansion.md, Docs/Weapons.md).
    public class GunCannonTests
    {
        static readonly MonsterDefinition Slime = Monsters.Shipped.Find("slime");
        static readonly Vec2 Right = new Vec2(1, 0);

        static (World World, Player Player) Holding(string weapon, string spare = null)
        {
            var world = new World(Maps.Room(30), TileMap.Center(15, 15), Monsters.Shipped, 1, new WorldConfig { EnemyTarget = 0 });
            var equipment = Gear.Wearing(weapon);
            if (spare != null) equipment.EquipSpare(Gear.Plain(spare));
            var player = world.AddPlayer("a", equipment);
            world.MonstersHold = true;
            world.MovePlayer(player.Id, player.Position, Right, 1);
            return (world, player);
        }

        static List<SimEvent> Run(World world, int ticks)
        {
            var events = new List<SimEvent>();
            for (int i = 0; i < ticks; i++)
            {
                world.Step();
                events.AddRange(world.TakeEvents());
            }
            return events;
        }

        // Fires till so many shots are out, and gives the ticks it took.
        static int Fire(World world, Player player, int shots)
        {
            world.SetAttacking(player.Id, true);
            int ticks = 0;
            for (int out_ = 0; out_ < shots; ticks++)
            {
                Assert.Less(ticks, 600);
                out_ += Run(world, 1).Count(e => e.Type == SimEventType.Attack);
            }
            world.SetAttacking(player.Id, false);
            return ticks;
        }

        static Enemy Tough(World world, Player player, float x, float y = 0)
        {
            var slime = world.SpawnEnemy(Slime, player.Position + new Vec2(x, y));
            slime.Health = slime.MaxHealth = 1_000_000;
            return slime;
        }

        static int Lost(Enemy enemy) => (int)(enemy.MaxHealth - enemy.Health);

        [Test]
        public void AGunFiresSixThenLoadsForAsLongAsItSays()
        {
            var (world, player) = Holding("iron_gun");
            Assert.AreEqual(6, world.LoadedOf(player));
            world.SetAttacking(player.Id, true);
            var shots = new List<int>();
            int loadings = 0;
            for (int tick = 0; tick < World.TicksPerSecond * 6; tick++)
                foreach (var e in Run(world, 1))
                {
                    if (e.Type == SimEventType.Attack) shots.Add(tick);
                    if (e.Type == SimEventType.Reload) loadings++;
                }
            Assert.Greater(shots.Count, 12);
            var gaps = shots.Zip(shots.Skip(1), (a, b) => b - a).ToList();
            for (int i = 0; i < gaps.Count; i++)
            {
                if (i % 6 == 5) Assert.That(gaps[i], Is.InRange(44, 47), "loading after the sixth");
                else Assert.LessOrEqual(gaps[i], 9, "quick between");
            }
            Assert.AreEqual(shots.Count / 6, loadings);
            // What a second of it is worth by the sheet is what it does.
            float cycle = (shots[12] - shots[0]) / 2f / World.TicksPerSecond, usual = PlayerStats.BaseAttacksPerSecond * 3 / 3.3f;
            Assert.AreEqual(6 / cycle / usual, player.Stats.Kind.Pace, 0.12f);
        }

        [Test]
        public void ARestFillsTheMagazine()
        {
            var (world, player) = Holding("iron_gun");
            Fire(world, player, 2);
            Assert.AreEqual(4, world.LoadedOf(player));
            Run(world, World.TicksPerSecond / 2);
            Assert.AreEqual(4, world.LoadedOf(player), "not yet");
            Run(world, World.TicksPerSecond * 11 / 10);
            Assert.AreEqual(6, world.LoadedOf(player));
        }

        [Test]
        public void NeitherARollNorASwapGetsRoundTheLoading()
        {
            var (world, player) = Holding("iron_gun", "iron_bow");
            Fire(world, player, 6);
            Assert.Greater(world.ReloadTicksLeft(player), 30);
            world.Roll(player.Id, new Vec2(0, 1));
            world.SetAttacking(player.Id, true);
            Assert.AreEqual(0, Run(world, 20).Count(e => e.Type == SimEventType.Attack), "a roll");
            Assert.IsTrue(world.SwapWeapons(player.Id));
            Assert.AreEqual(0, world.ReloadTicksLeft(player), "the bow has nothing to load");
            Assert.AreEqual(1, Run(world, 13).Count(e => e.Type == SimEventType.Attack), "the bow does not wait for the gun");
            world.SetAttacking(player.Id, false);
            Assert.IsTrue(world.SwapWeapons(player.Id));
            Assert.Greater(world.ReloadTicksLeft(player), 0, "still loading");
            Run(world, World.TicksPerSecond * 3 / 2);
            Assert.AreEqual(6, world.LoadedOf(player), "loaded meanwhile");
        }

        [Test]
        public void AttackSpeedShortensTheLoading()
        {
            var plain = PlayerStats.From(Gear.Wearing("iron_gun"));
            Assert.AreEqual(1.5f, plain.ReloadSeconds, 1e-3);
            var archer = PlayerStats.From(Gear.Wearing("iron_gun"), new[] { Classes.Shipped.Classes.First(c => c.Id == "archer") });
            Assert.AreEqual(1.5f * plain.AttacksPerSecond / archer.AttacksPerSecond, archer.ReloadSeconds, 1e-3);
            Assert.Less(archer.ReloadSeconds, plain.ReloadSeconds);
        }

        [Test]
        public void OnlyAGunHasAMagazine()
        {
            foreach (var kind in Gear.Data.WeaponKinds) Assert.AreEqual(kind.Id == "gun" ? 6 : 0, kind.Magazine, kind.Id);
            var (world, player) = Holding("iron_bow");
            Assert.AreEqual(0, world.LoadedOf(player));
            Assert.AreEqual(0, world.ReloadTicksLeft(player));
        }

        [Test]
        public void AShellBurstsWhereItLandsAndPushesAllAway()
        {
            var (world, player) = Holding("iron_cannon");
            var struck = Tough(world, player, 3);
            var beside = Tough(world, player, 3.4f, 0.8f);
            var far = Tough(world, player, 3, 3);
            var from = struck.Position;
            Fire(world, player, 1);
            Run(world, World.TicksPerSecond);
            Assert.Greater(Lost(struck), 0);
            Assert.Greater(Lost(beside), 0, "within the burst");
            Assert.AreEqual(0, Lost(far));
            float pushed = struck.Position.X - from.X;

            var (other, archer) = Holding("iron_bow");
            var pricked = Tough(other, archer, 3);
            from = pricked.Position;
            Fire(other, archer, 1);
            Run(other, World.TicksPerSecond);
            Assert.Greater(pushed, (pricked.Position.X - from.X) * 1.3f, "harder than an arrow");
        }

        [Test]
        public void AVolleyEmptiesTheMagazineThenLoads()
        {
            var (world, player) = Holding("iron_gun");
            var slime = Tough(world, player, 1.5f);
            Assert.IsTrue(world.UseWeaponArt(player.Id, Right));
            var events = Run(world, World.TicksPerSecond);
            Assert.AreEqual(6, events.Count(e => e.Type == SimEventType.Hit && e.Target == slime.Id));
            Assert.AreEqual(1, events.Count(e => e.Type == SimEventType.Reload));
            Assert.Greater(world.ReloadTicksLeft(player), 0);
            Assert.AreEqual(0, world.LoadedOf(player));
        }

        [Test]
        public void ABulletMissesNoSmallMonsterAndPushesItOn()
        {
            for (float x = 2; x < 3; x += 0.1f)
            {
                var (world, player) = Holding("iron_gun");
                var slime = Tough(world, player, x);
                float at = slime.Position.X;
                Fire(world, player, 1);
                Run(world, 15);
                Assert.Greater(Lost(slime), 0, $"at {x}");
                Assert.Greater(slime.Position.X, at, $"at {x}: pushed on, not back");
            }
        }

        [Test]
        public void AVolleyWithAnEmptyMagazineIsThreeShots()
        {
            var (world, player) = Holding("iron_gun");
            Fire(world, player, 6);
            Run(world, 5);
            var slime = Tough(world, player, 1.5f);
            Assert.IsTrue(world.UseWeaponArt(player.Id, Right));
            Assert.AreEqual(3, Run(world, World.TicksPerSecond).Count(e => e.Type == SimEventType.Hit && e.Target == slime.Id));
        }

        [Test]
        public void ABombardmentDropsThreeShellsOnTheNearestAhead()
        {
            var (world, player) = Holding("iron_cannon");
            var near = Tough(world, player, 4, 1);
            var beside = Tough(world, player, 4.6f, 1.6f);
            var behind = Tough(world, player, -2);
            Assert.IsTrue(world.UseWeaponArt(player.Id, Right));
            Assert.AreEqual(0, Run(world, World.TicksPerSecond / 2).Count(e => e.Type == SimEventType.Hit), "in the air");
            var events = Run(world, World.TicksPerSecond);
            Assert.AreEqual(3, events.Count(e => e.Type == SimEventType.Art && World.ArtPhaseOf(e.Amount) == ArtPhase.Strike));
            Assert.Greater(events.Count(e => e.Type == SimEventType.Hit && e.Target == near.Id), 1);
            Assert.Greater(Lost(beside), 0);
            Assert.AreEqual(0, Lost(behind));
        }

        // Boomerangs, spears and hammers are put away whatever they come from; the one somebody has is still theirs, and works.
        [TestCase("throwing", "iron_boomerang")]
        [TestCase("spear", "iron_spear")]
        [TestCase("hammer", "iron_hammer")]
        public void AHiddenKindComesFromNowhereButStaysWithWhoHasOne(string kind, string held)
        {
            var all = Gear.Data.Bases.Where(b => b.Kind?.Id == kind).ToList();
            Assert.IsTrue(all.Any(b => b.IsEliteUnique) && all.Any(b => b.Trait != null) && all.Any(b => b.Set != null) && all.Any(b => World.IsRiftSource(b.Legendary)), "kept in the sheets");
            Assert.IsTrue(all.All(b => b.IsHidden));
            Assert.IsTrue(Gear.Data.Recipes.Where(r => r.Item?.Kind?.Id == kind).All(r => r.Hidden));
            foreach (var id in new[] { "crossbow", "gun", "cannon", "bow" })
                Assert.IsTrue(Gear.Data.Bases.Where(b => b.Kind?.Id == id).All(b => !b.IsHidden), id);
            var (world, player) = Holding(held);
            var slime = Tough(world, player, kind == "throwing" ? 2 : 1);
            Fire(world, player, 1);
            Run(world, World.TicksPerSecond * 2);
            Assert.Greater(Lost(slime), 0);
        }

        // The archer's skills go with every ranged weapon.
        [TestCase("iron_bow")]
        [TestCase("iron_crossbow")]
        [TestCase("iron_gun")]
        [TestCase("iron_cannon")]
        public void TheArcherFightsWithEveryRangedWeapon(string weapon)
        {
            var archer = Classes.Shipped.Classes.First(c => c.Id == "archer");
            Assert.AreEqual(archer.Weapon, Gear.Data.FindBase(weapon).Kind.Branch);
        }

        [Test]
        public void TheRoundsAndTheLoadingAreSent()
        {
            var self = new SelfState(0, new Vec2(1, 1), 50, 100, 5, rounds: 4, reloadTicks: 45);
            var sent = SnapshotMessage.Decode(new SnapshotMessage(1, self, new EntityState[0], new ProjectileState[0], new HazardState[0], new SimEvent[0]).Encode()).Self;
            Assert.AreEqual(4, sent.Rounds);
            Assert.AreEqual(45, sent.ReloadTicks);
        }

        // What the screen shows of the magazine is what is in it, shot by shot; not full until the last one is gone.
        [Test]
        public void ThePlayerSeesTheRoundsGoOneByOne()
        {
            var host = new WorldHost(7, Monsters.Shipped, Gear.Data, new HostConfig { StarterGear = new[] { "iron_gun" } }, new WorldConfig { EnemyTarget = 0 },
                Bosses.Shipped, Classes.Shipped, Tiles.Shipped);
            var client = new WorldClient("key", "a", Monsters.Shipped, Bosses.Shipped, Gear.Data, Classes.Shipped, new string[0], Tiles.Shipped);
            void Deliver()
            {
                foreach (var message in host.TakeOutgoing()) client.Receive(message.Data);
            }
            host.Receive(1, client.JoinMessage());
            Deliver();
            var seen = new List<int>();
            void Tick(int ticks)
            {
                for (int i = 0; i < ticks; i++)
                {
                    host.Tick();
                    Deliver();
                    client.AdvanceRenderClock(World.TickSeconds);
                    if (seen.Count == 0 || seen[seen.Count - 1] != client.LoadedRounds) seen.Add(client.LoadedRounds);
                }
            }
            Tick(2);
            Assert.AreEqual(6, client.Magazine);
            host.World.SetAttacking(client.PlayerId, true);
            Tick(World.TicksPerSecond * 3);
            CollectionAssert.AreEqual(new[] { 6, 5, 4, 3, 2, 1, 0 }, seen.Take(7));
            Assert.GreaterOrEqual(seen[7], 5, "loaded again");
            host.World.SetAttacking(client.PlayerId, false);
            Tick(World.TicksPerSecond * 2);
            Assert.AreEqual(6, client.LoadedRounds, "a rest fills it");
            Assert.IsFalse(client.Reloading);
        }

        // A shot let go against a body is over before any snapshot carries it: the host says so, with where and what it was,
        // and says nothing of one the screen sees fly.
        [TestCase("iron_gun", ShotLook.Bullet)]
        [TestCase("iron_cannon", ShotLook.Shell)]
        [TestCase("iron_orb", ShotLook.Orb)]
        [TestCase("iron_wand", ShotLook.Spark)]
        public void AShotOverBeforeItIsSeenStillTellsTheScreenWhereItEnded(string weapon, ShotLook look)
        {
            foreach (bool close in new[] { true, false })
            {
                var host = new WorldHost(7, Monsters.Shipped, Gear.Data, new HostConfig { StarterGear = new[] { weapon } }, new WorldConfig { EnemyTarget = 0 },
                    Bosses.Shipped, Classes.Shipped, Tiles.Shipped);
                var client = new WorldClient("key", "a", Monsters.Shipped, Bosses.Shipped, Gear.Data, Classes.Shipped, new string[0], Tiles.Shipped);
                var seen = new HashSet<int>();
                var told = new List<SimEvent>();
                int attacks = 0;
                void Tick(int ticks)
                {
                    for (int i = 0; i < ticks; i++)
                    {
                        host.Tick();
                        foreach (var message in host.TakeOutgoing()) client.Receive(message.Data);
                        client.AdvanceRenderClock(World.TickSeconds);
                        foreach (var shot in client.Projectiles()) seen.Add(shot.Id);
                        foreach (var e in client.TakeEvents())
                        {
                            if (e.Type == SimEventType.ShotSpent) told.Add(e);
                            if (e.Type == SimEventType.Attack && e.Source == client.PlayerId) attacks++;
                        }
                    }
                }
                host.Receive(1, client.JoinMessage());
                Tick(2);
                var player = host.World.Players.Single();
                host.World.MonstersHold = true;
                host.World.MovePlayer(player.Id, player.Position, Right, 1);
                var slime = Tough(host.World, player, close ? 0.4f : 3);
                host.World.SetAttacking(player.Id, true);
                Tick(World.TicksPerSecond * 3);
                host.World.SetAttacking(player.Id, false);
                Tick(World.TicksPerSecond * 2);

                Assert.Greater(attacks, 1);
                Assert.Greater(Lost(slime), 0);
                Assert.IsEmpty(told.Where(e => seen.Contains(e.Source)), "never of one the screen drew");
                Assert.AreEqual(attacks, seen.Count + told.Count, "every shot is seen to fly or told to have ended");
                if (!close)
                {
                    Assert.IsEmpty(told);
                    continue;
                }
                Assert.IsNotEmpty(told);
                foreach (var e in told)
                {
                    Assert.AreEqual(look, World.SpentLook(e.Amount));
                    Assert.Greater(World.SpentRadius(e.Amount), 0.05f);
                    Assert.Less(Vec2.Distance(e.Position, player.Position), 2, "where it struck, the slime pushed on a little");
                    Assert.Greater(e.Direction.X, 0.9f);
                }
            }
        }
    }
}
