using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    public class NetTests
    {
        // A host and its clients in one process, passing the encoded messages straight across.
        internal sealed class Session
        {
            public readonly WorldHost Host;
            public readonly Dictionary<ulong, WorldClient> Clients = new Dictionary<ulong, WorldClient>();

            public Session(HostConfig config = null, BossData bosses = null) =>
                Host = new WorldHost(7, Monsters.Shipped, Gear.Data, config, new WorldConfig { EnemyTarget = 0 }, bosses, Classes.Shipped, Tiles.Shipped);

            public WorldClient Join(ulong connection, string name, string version = Protocol.Version, params string[] classes)
            {
                var client = new WorldClient("key" + connection, name, Monsters.Shipped, Bosses.Shipped, Gear.Data, Classes.Shipped, classes, Tiles.Shipped);
                Clients[connection] = client;
                Host.Receive(connection, version == Protocol.Version ? client.JoinMessage() : new JoinMessage(client.PlayerKey, name, null, version).Encode());
                Deliver();
                return client;
            }

            // Every skill of the client's classes learned at rank 1 on the host, and the new slots sent back.
            public void Teach(WorldClient client)
            {
                World.TeachAll(Host.World.FindPlayer(client.PlayerId), 1);
                Tick();
            }

            // Hands a command from a client to the host, as the transport would.
            public void Send(ulong connection, byte[] message)
            {
                Assert.IsNotNull(message);
                Host.Receive(connection, message);
            }

            public void Deliver()
            {
                foreach (var message in Host.TakeOutgoing())
                {
                    if (Clients.TryGetValue(message.Connection, out var client)) client.Receive(message.Data);
                }
            }

            public void Tick(int ticks = 1, Func<WorldClient, (Vec2 Move, Vec2 Aim, bool Attack)> controls = null)
            {
                for (int i = 0; i < ticks; i++)
                {
                    foreach (var pair in Clients)
                    {
                        var (move, aim, attack) = controls?.Invoke(pair.Value) ?? (Vec2.Zero, Vec2.Zero, false);
                        byte[] input = pair.Value.Step(move, aim, attack);
                        if (input != null) Host.Receive(pair.Key, input);
                    }
                    Host.Tick();
                    Deliver();
                    foreach (var client in Clients.Values) client.AdvanceRenderClock(World.TickSeconds);
                }
            }
        }

        // What a fight does to the ground itself (BossFloor): the same tiles at every client, one who joins mid-fight too,
        // and clean again when it is over or the boss is gone.
        [Test]
        public void ABossesSpoiltGroundReachesEveryClient()
        {
            var session = new Session(bosses: Bosses.Shipped);
            var alice = session.Join(1, "앨리스");
            var boss = session.Host.World.PlaceBoss(Bosses.Shipped.Bosses[0], alice.Position + new Vec2(4, 0), 8);
            int left = (int)boss.Home.X - 9, bottom = (int)boss.Home.Y - 9;
            boss.Floor = new BossFloor(boss.Id, left, bottom, 19, 18, (x, y) => true);
            session.Tick(3);
            Assert.IsEmpty(alice.BossFloors, "clean ground is not told");
            boss.Floor.Set(left, bottom, BossFloor.Rotten);
            boss.Floor.Set(left + 18, bottom + 17, BossFloor.Rotten);
            // One of every kind there is, side by side: none may run over into the next.
            var kinds = new[] { BossFloor.Embers, BossFloor.Embers, BossFloor.Frost, BossFloor.Swallowed, BossFloor.Embers };
            for (int i = 0; i < kinds.Length; i++) boss.Floor.Set(left + 7 + i, bottom + 3, kinds[i]);
            session.Tick(3);
            var bob = session.Join(2, "밥");
            foreach (var client in new[] { alice, bob })
            {
                var floor = client.BossFloors.Single();
                Assert.AreEqual((boss.Id, 2 + kinds.Length), (floor.Boss, floor.Spoilt));
                CollectionAssert.AreEqual(boss.Floor.Pack(), floor.Pack());
                foreach (var (x, y) in boss.Floor.Within(_ => true)) Assert.AreEqual(boss.Floor.At(x, y), floor.At(x, y), $"{x},{y}");
                Assert.AreEqual(BossFloor.Rotten, floor.At(left + 18, bottom + 17));
                Assert.AreEqual(BossFloor.Clean, floor.At(left + 19, bottom + 17));
            }
            foreach (var (x, y) in boss.Floor.Within(_ => true)) boss.Floor.Set(x, y, BossFloor.Clean);
            session.Tick();
            Assert.IsEmpty(alice.BossFloors);
            Assert.IsEmpty(bob.BossFloors);
            byte[] cut = new BossFloorMessage(boss.Id, null).Encode();
            Assert.IsNull(BossFloorMessage.Decode(cut).Floor);
        }

        // What the twins of the gate branded each player with: everyone sees everyone's, their own too, until it is out.
        [Test]
        public void ABrandReachesEveryClient()
        {
            var session = new Session(bosses: Bosses.Shipped);
            var alice = session.Join(1, "앨리스");
            var bob = session.Join(2, "밥");
            session.Tick(3);
            Assert.IsEmpty(alice.Brands());
            session.Host.World.Players.Single(p => p.Id == alice.PlayerId).Afflictions.SetBrand(BrandKind.Fire, 20);
            session.Host.World.Players.Single(p => p.Id == bob.PlayerId).Afflictions.SetBrand(BrandKind.Cold, 200);
            session.Tick(3);
            foreach (var client in new[] { alice, bob })
                CollectionAssert.AreEquivalent(new[] { (alice.PlayerId, BrandKind.Fire), (bob.PlayerId, BrandKind.Cold) }, client.Brands().ToArray());
            session.Tick(30);
            Assert.AreEqual((bob.PlayerId, BrandKind.Cold), alice.Brands().Single());
        }

        [Test]
        public void MessagesSurviveEncoding()
        {
            var input = InputMessage.Decode(new InputMessage(12, new Vec2(1.5f, -2), new Vec2(0, 1), true).Encode());
            Assert.AreEqual(12, input.Sequence);
            Assert.AreEqual(new Vec2(1.5f, -2), input.Position);
            Assert.IsTrue(input.Attacking);

            var join = JoinMessage.Decode(new JoinMessage("key", "앨리스", new[] { "warrior", "fire_mage" }).Encode());
            Assert.AreEqual("앨리스", join.Name);
            CollectionAssert.AreEqual(new[] { "warrior", "fire_mage" }, join.Classes);

            var welcome = WelcomeMessage.Decode(new WelcomeMessage(3, ulong.MaxValue, 64, 32, new Vec2(5, 6), new[] { 1, 0 }).Encode());
            Assert.AreEqual(ulong.MaxValue, welcome.Seed);
            Assert.AreEqual(32, welcome.Height);
            CollectionAssert.AreEqual(new[] { 1, 0 }, welcome.Classes);

            var skill = SkillCommandMessage.Decode(new SkillCommandMessage(3, new Vec2(0.6f, -0.8f)).Encode());
            Assert.AreEqual(3, skill.Slot);
            Assert.AreEqual(new Vec2(0.6f, -0.8f), skill.Aim);

            var roster = RosterMessage.Decode(new RosterMessage(
                new Dictionary<int, string> { [4] = "앨리스", [5] = "밥" },
                new Dictionary<int, IReadOnlyList<int>> { [4] = new[] { 1 } }).Encode());
            Assert.AreEqual("밥", roster.Names[5]);
            CollectionAssert.AreEqual(new[] { 1 }, roster.Classes[4]);
            Assert.IsEmpty(roster.Classes[5]);

            var snapshot = SnapshotMessage.Decode(new SnapshotMessage(
                99,
                new SelfState(2, new Vec2(1, 2), 50, 100, 5, new[] { 0, 120, 7, 0 }, new[] { 0, 0, 0, 240 }, 250),
                new[] { new EntityState(7, EntityKind.Boss, 0, new Vec2(703.3f, 4.71f), new Vec2(-1, 0), 1234.2f, 2000, (byte)BossState.Telegraph, 2) },
                new[]
                {
                    new ProjectileState(8, new Vec2(5, 6), new Vec2(-7, 0.5f), 0.3f),
                    new ProjectileState(10, new Vec2(1, 1), new Vec2(12, 0), 0.25f, true, SkillTag.Ranged | SkillTag.Fire | SkillTag.Lightning),
                },
                new[] { new HazardState(9, HazardShape.Cone, new Vec2(3, 900), new Vec2(0, 1), 4.5f, 110, 12, 21, true, AttackWarning.Strong, 4, beat: 17) },
                new[]
                {
                    new SimEvent(SimEventType.Hit, 1, 7, 6, critical: true),
                    new SimEvent(SimEventType.Burst, 1, amount: 2, position: new Vec2(812.5f, 1003.25f)),
                }).Encode());
            Assert.AreEqual(99, snapshot.Tick);
            Assert.AreEqual(2, snapshot.Self.Corrections);
            CollectionAssert.AreEqual(new[] { 0, 120, 7, 0 }, snapshot.Self.Cooldowns);
            CollectionAssert.AreEqual(new[] { 0, 0, 0, 240 }, snapshot.Self.Buffs);
            Assert.AreEqual(250, snapshot.Self.ConsumableCooldown);
            var entity = snapshot.Entities.Single();
            Assert.AreEqual(EntityKind.Boss, entity.Kind);
            Assert.AreEqual((byte)BossState.Telegraph, entity.State);
            Assert.AreEqual(2, entity.Phase);
            Assert.AreEqual(1235, entity.Health, "health travels as a whole number, rounded up");
            Assert.AreEqual(703.3f, entity.Position.X, 1 / 64f);
            Assert.AreEqual(4.71f, entity.Position.Y, 1 / 64f);
            var projectile = snapshot.Projectiles[0];
            Assert.AreEqual(-7, projectile.Velocity.X, 1 / 64f);
            Assert.AreEqual(0.3f, projectile.Radius, 1 / 32f);
            Assert.IsFalse(projectile.Friendly, "a boss's");
            Assert.AreEqual(SkillTag.None, projectile.Tags);
            Assert.IsTrue(snapshot.Projectiles[1].Friendly);
            Assert.AreEqual(SkillTag.Ranged | SkillTag.Fire | SkillTag.Lightning, snapshot.Projectiles[1].Tags);
            var hazard = snapshot.Hazards.Single();
            Assert.AreEqual(HazardShape.Cone, hazard.Shape);
            Assert.AreEqual(900, hazard.Position.Y, 1 / 64f);
            Assert.AreEqual(110, hazard.Width, 1 / 8f);
            Assert.AreEqual(4.5f, hazard.Size, 1 / 8f);
            Assert.AreEqual(12, hazard.TicksLeft);
            Assert.AreEqual(21, hazard.Duration);
            Assert.IsTrue(hazard.Harmful);
            Assert.AreEqual(AttackWarning.Strong, hazard.Warning);
            Assert.AreEqual(4, hazard.Cause);
            Assert.AreEqual(17, hazard.Beat, "beside its warning, in one byte");
            Assert.AreEqual(-1, entity.Facing.X, 0.001f);
            Assert.AreEqual(0, entity.Facing.Y, 0.03f);
            var hit = snapshot.Events[0];
            Assert.IsTrue(hit.Critical);
            Assert.AreEqual(6, hit.Amount);
            Assert.AreEqual(7, hit.Target);
            var burst = snapshot.Events[1];
            Assert.AreEqual(SimEventType.Burst, burst.Type);
            Assert.AreEqual(2, burst.Amount);
            // Anywhere on the 1024-tile map (2026-11-12: past 512 everything used to arrive at 512).
            Assert.AreEqual(new Vec2(812.5f, 1003.25f), burst.Position);
        }

        [Test]
        public void TwoPlayersJoinTheSameCavesAndSeeEachOther()
        {
            var session = new Session();
            var alice = session.Join(1, "앨리스");
            var bob = session.Join(2, "밥");

            Assert.AreEqual(ClientStatus.Playing, alice.Status);
            Assert.AreEqual(ClientStatus.Playing, bob.Status);
            Assert.AreNotEqual(alice.PlayerId, bob.PlayerId);
            var map = session.Host.World.Map;
            for (int y = 0; y < map.Height; y++)
            {
                for (int x = 0; x < map.Width; x++) Assert.AreEqual(map[x, y], bob.Map[x, y]);
            }
            CollectionAssert.AreEquivalent(new[] { "앨리스", "밥" }, alice.Names.Values);

            // Alice walks right for a second; Bob sees her arrive a few ticks later.
            session.Tick(World.TicksPerSecond, c => c == alice ? (new Vec2(1, 0), new Vec2(1, 0), false) : (Vec2.Zero, Vec2.Zero, false));
            session.Tick(10);

            var hostAlice = session.Host.World.FindPlayer(alice.PlayerId);
            Assert.AreEqual(alice.Position, hostAlice.Position, "the host took every step");
            var seenByBob = bob.Others().Single(e => e.Id == alice.PlayerId);
            Assert.AreEqual(hostAlice.Position.X, seenByBob.Position.X, 0.01f);
            Assert.AreEqual("앨리스", seenByBob.Name);
            Assert.Greater(seenByBob.Position.X, session.Host.World.Spawn.X + 2);
        }

        [Test]
        public void ClientsSwingAndTheHostKills()
        {
            var session = new Session();
            var alice = session.Join(1, "앨리스");
            var slime = session.Host.World.SpawnEnemy(Monsters.Shipped.Find("slime"), alice.Position + new Vec2(1.2f, 0));

            var events = new List<SimEvent>();
            for (int i = 0; i < 20 * World.TicksPerSecond && !slime.IsDead; i++)
            {
                session.Tick(1, _ => (Vec2.Zero, new Vec2(1, 0), true));
                events.AddRange(alice.TakeEvents());
            }

            Assert.IsTrue(slime.IsDead);
            Assert.IsTrue(events.Any(e => e.Type == SimEventType.Hit && e.Source == alice.PlayerId && e.Target == slime.Id));
            // The client draws others WorldClient.InterpolationDelayTicks behind its latest snapshot, sent every other tick.
            session.Tick(8);
            Assert.IsFalse(alice.Others().Any(e => e.Id == slime.Id), "gone from the client too");
        }

        // A fallen boss leaves the snapshot's entities at once; its fall must still reach the players who saw it, or
        // their screens never say "○○ 처치!".
        [Test]
        public void ABossFallReachesThePlayersNearby()
        {
            var session = new Session(bosses: Bosses.Shipped);
            var alice = session.Join(1, "앨리스");
            var boss = session.Host.World.PlaceBoss(Bosses.Shipped.Bosses[0], alice.Position + new Vec2(4, 0), 8);
            session.Tick(4);
            alice.TakeEvents();

            session.Host.World.Hurt(boss, (int)boss.MaxHealth);
            var events = new List<SimEvent>();
            for (int i = 0; i < 4; i++)
            {
                session.Tick();
                events.AddRange(alice.TakeEvents());
            }

            Assert.IsTrue(boss.IsDead);
            Assert.IsTrue(events.Any(e => e.Type == SimEventType.Died && e.Source == boss.Id), "the boss's fall reached the client");
        }

        [Test]
        public void TheHostCorrectsMovesItRefuses()
        {
            var session = new Session();
            var alice = session.Join(1, "앨리스");
            var start = alice.Position;

            session.Host.Receive(1, new InputMessage(1, start + new Vec2(4, 0), new Vec2(1, 0), false).Encode());
            session.Host.Tick();
            session.Host.Tick();
            session.Deliver();

            Assert.AreEqual(start, session.Host.World.FindPlayer(alice.PlayerId).Position);
            Assert.AreEqual(start, alice.Position);
        }

        // The roll is the client's own, like its walking: it moves first, and the host takes the faster steps and gives
        // the unhurt ticks (World.Roll.cs).
        [Test]
        public void TheHostTakesAClientsRollAndOthersAreTold()
        {
            var session = new Session();
            var alice = session.Join(1, "앨리스");
            var bob = session.Join(2, "밥");
            session.Tick(4);
            bob.TakeEvents();
            var player = session.Host.World.FindPlayer(alice.PlayerId);
            var start = alice.Position;
            // Somewhere with room to roll east.
            Assert.IsFalse(Collision.Overlaps(alice.Map, start + new Vec2(World.RollDistance, 0), World.PlayerRadius), "the spawn has room east");

            var events = new List<SimEvent>();
            for (int i = 0; i < World.RollTicks + 2; i++)
            {
                session.Host.Receive(1, alice.Step(new Vec2(1, 0), Vec2.Zero, false, roll: i == 0));
                session.Host.Receive(2, bob.Step(Vec2.Zero, Vec2.Zero, false));
                if (i == 0)
                {
                    Assert.IsTrue(alice.Rolling);
                    Assert.IsFalse(alice.CanRoll);
                }
                session.Host.Tick();
                if (i == 0) Assert.IsTrue(player.Dodging, "unhurt from the tick the host hears of it");
                session.Deliver();
                events.AddRange(bob.TakeEvents());
            }

            // Nine ticks of the roll and two of walking.
            float walked = 2 * alice.MoveSpeed * World.TickSeconds;
            Assert.AreEqual(World.RollDistance + walked, alice.Position.X - start.X, 1e-3f);
            Assert.AreEqual(alice.Position, player.Position, "the host went along");
            Assert.AreEqual(0, player.Corrections);
            Assert.AreEqual(1, player.Rolls);
            Assert.AreEqual(1, alice.Rolls);
            Assert.AreEqual(1, events.Count(e => e.Type == SimEventType.Rolled && e.Source == alice.PlayerId), "the other player's screen is told once");
        }

        [Test]
        public void TheRollsFirstMessagesCanBeLost()
        {
            var session = new Session();
            var alice = session.Join(1, "앨리스");
            session.Tick(4);
            var player = session.Host.World.FindPlayer(alice.PlayerId);

            for (int i = 0; i < World.RollTicks; i++)
            {
                byte[] input = alice.Step(new Vec2(1, 0), Vec2.Zero, false, roll: i == 0);
                // The first two never arrive.
                if (i >= 2) session.Host.Receive(1, input);
                session.Host.Tick();
                session.Deliver();
            }

            Assert.AreEqual(1, player.Rolls);
            Assert.AreEqual(alice.Position, player.Position);
            Assert.AreEqual(0, player.Corrections);
        }

        // Three rolls stored (2027-01-01): the client's own count and the host's go together, and the fourth waits for both.
        [Test]
        public void TheClientAndTheHostCountTheSameRolls()
        {
            var session = new Session();
            var alice = session.Join(1, "앨리스");
            session.Tick(4);
            var player = session.Host.World.FindPlayer(alice.PlayerId);
            Assert.AreEqual(3, alice.RollCharges.Ready);

            for (int i = 0; i < World.RollChargeTicks - 5; i++)
            {
                session.Host.Receive(1, alice.Step(new Vec2(i / 20 % 2 == 0 ? 1 : -1, 0), Vec2.Zero, false, roll: true));
                session.Host.Tick();
                session.Deliver();
            }
            Assert.AreEqual(3, alice.Rolls, "asked every tick, three came of it");
            Assert.AreEqual(3, player.Rolls);
            Assert.AreEqual(0, player.Corrections);
            Assert.AreEqual(0, alice.RollCharges.Ready);
            for (int i = 0; i < 10; i++)
            {
                session.Host.Receive(1, alice.Step(Vec2.Zero, Vec2.Zero, false, roll: true));
                session.Host.Tick();
                session.Deliver();
            }
            Assert.AreEqual(4, alice.Rolls, "the first one is back");
            Assert.AreEqual(4, player.Rolls);
        }

        // A count that went apart (a roll the host never heard of) comes back to the host's once no roll is on its way.
        [Test]
        public void TheClientsRollsComeBackToTheHosts()
        {
            var session = new Session();
            var alice = session.Join(1, "앨리스");
            session.Tick(4);
            var player = session.Host.World.FindPlayer(alice.PlayerId);
            player.RollCharges = new RollCharges(0, World.RollChargeTicks);
            session.Tick(4);
            Assert.AreEqual(0, alice.RollCharges.Ready);
            Assert.AreEqual(player.RollCharges.Charged, alice.RollCharges.Charged, 4);
        }

        [Test]
        public void AClientCannotRollAgainBeforeTheGapAndTheHostRefusesOneThatTries()
        {
            var session = new Session();
            var alice = session.Join(1, "앨리스");
            session.Tick(4);
            var player = session.Host.World.FindPlayer(alice.PlayerId);

            session.Host.Receive(1, alice.Step(new Vec2(1, 0), Vec2.Zero, false, roll: true));
            session.Host.Tick();
            for (int i = 0; i < World.RollTicks + 2; i++)
            {
                session.Host.Receive(1, alice.Step(new Vec2(1, 0), Vec2.Zero, false, roll: true));
                session.Host.Tick();
            }
            session.Deliver();
            Assert.AreEqual(1, alice.Rolls, "the key held down does not roll again");
            Assert.AreEqual(1, player.Rolls);

            // A message that claims a second roll at once: the host does not take it, and puts the player back.
            var at = player.Position;
            byte[] still = alice.Step(Vec2.Zero, Vec2.Zero, false);
            session.Host.Receive(1, still);
            var input = InputMessage.Decode(still);
            var claimed = PlayerMotor.Roll(alice.Map, at, new Vec2(1, 0));
            session.Host.Receive(1, new InputMessage(input.Sequence + 1, claimed, new Vec2(1, 0), false, 1, new Vec2(1, 0)).Encode());
            session.Host.Tick();
            Assert.AreEqual(1, player.Rolls);
            Assert.AreEqual(at, player.Position);
            Assert.AreEqual(1, player.Corrections);
        }

        [Test]
        public void TheRollRidesTheInputMessage()
        {
            var input = InputMessage.Decode(new InputMessage(40, new Vec2(1, 2), new Vec2(0, 1), false, 3, new Vec2(-1, 0)).Encode());
            Assert.AreEqual(3, input.RollAge);
            Assert.AreEqual(38, input.RollStart);
            Assert.AreEqual(-1, input.RollDirection.X, 0.02f);
            Assert.AreEqual(0, input.RollDirection.Y, 0.02f);
            Assert.AreEqual(0, InputMessage.Decode(new InputMessage(1, Vec2.Zero, Vec2.Zero, false).Encode()).RollAge);
        }

        [Test]
        public void WrongVersionsAndFullHostsAreRefused()
        {
            var session = new Session(new HostConfig { MaxPlayers = 1 });
            var stranger = session.Join(1, "옛날 사람", version: "0.0.1");
            Assert.AreEqual(ClientStatus.Refused, stranger.Status);
            StringAssert.Contains("버전", stranger.RefusedReason);

            session.Join(2, "앨리스");
            var late = session.Join(3, "밥");
            Assert.AreEqual(ClientStatus.Refused, late.Status);
            Assert.AreEqual(1, session.Host.PlayerCount);
        }

        [Test]
        public void OlderClientsAreToldTheVersionDiffers()
        {
            // How a 0.4.0 client wrote its join, before classes.
            using var stream = new MemoryStream();
            using (var writer = new BinaryWriter(stream))
            {
                writer.Write((byte)MessageType.Join);
                writer.Write("key");
                writer.Write("옛날 사람");
                writer.Write("0.4.0");
            }
            var session = new Session();
            var old = new WorldClient("key", "옛날 사람", Monsters.Shipped);
            session.Clients[1] = old;

            session.Host.Receive(1, stream.ToArray());
            session.Deliver();

            Assert.AreEqual(ClientStatus.Refused, old.Status);
            StringAssert.Contains("0.4.0", old.RefusedReason);
        }

        [Test]
        public void TheHostKeepsTheClassesItsRulesAllow()
        {
            var session = new Session();
            var alice = session.Join(1, "앨리스", Protocol.Version, "fire_mage", "nobody", "fire_mage", "warrior");
            var bob = session.Join(2, "밥");

            // A new character starts with one class at most (2026-11-09): the rest are picked in the game as the level
            // opens slots.
            CollectionAssert.AreEqual(new[] { "fire_mage" }, alice.Classes.Select(c => c.Id));
            CollectionAssert.IsEmpty(bob.Classes, "none asked, none given");
            var host = session.Host.World.FindPlayer(alice.PlayerId);
            host.Experience = Leveling.TotalFor(25);
            session.Send(1, alice.ClassCommand(new[] { Classes.Shipped.Find("fire_mage"), Classes.Shipped.Find("warrior") }, null));
            session.Tick(4);
            CollectionAssert.AreEqual(new[] { "fire_mage", "warrior" }, alice.Classes.Select(c => c.Id));
            Assert.AreEqual(1, alice.RankOf(Classes.Skill("shield_bash")), "the client hears the new class's first skill is learned, though no coins changed hands");
            CollectionAssert.AreEqual(new[] { "fireball", "shield_bash" }, alice.Skills.Select(s => s.Id), "a new character knows each class's first skill");
            CollectionAssert.AreEqual(alice.Skills, session.Host.World.FindPlayer(alice.PlayerId).Skills);
            session.Teach(alice);
            CollectionAssert.AreEqual(new[] { "fireball", "flame_brand", "fire_ring", "burning_ground", "shield_bash", "block_stance", "taunt", "charge" },
                alice.Skills.Select(s => s.Id));
            CollectionAssert.AreEqual(alice.Skills, session.Host.World.FindPlayer(alice.PlayerId).Skills);
            Assert.AreEqual(host.Stats.MaxHealth, alice.Stats.MaxHealth, 0.001f, "the warrior passive counts on the client too");
            CollectionAssert.AreEqual(alice.Classes, bob.ClassesOf(alice.PlayerId));
            Assert.IsEmpty(bob.Skills);

            var strict = new Session(new HostConfig { MaxClasses = 1 });
            var carol = strict.Join(1, "캐롤", Protocol.Version, "warrior", "fire_mage");
            CollectionAssert.AreEqual(new[] { "warrior" }, carol.Classes.Select(c => c.Id));
            Assert.AreEqual(1, carol.Skills.Count, "only the basic skill until points are spent");
            strict.Teach(carol);
            Assert.AreEqual(8, carol.Skills.Count, "eight of the eleven learned fill the slots");
        }

        [Test]
        public void SkillsGoThroughTheHost()
        {
            var session = new Session();
            var alice = session.Join(1, "앨리스", Protocol.Version, "fire_mage");
            var bob = session.Join(2, "밥");
            var world = session.Host.World;
            var host = world.FindPlayer(alice.PlayerId);
            session.Teach(alice);
            const int fireball = 0;
            const int flameBrand = 1;

            session.Send(1, alice.SkillCommand(flameBrand, Vec2.Zero));
            session.Tick(4);

            Assert.IsTrue(host.HasBuff(flameBrand));
            Assert.Greater(alice.BuffLeft(flameBrand), 7);
            Assert.Greater(alice.CooldownLeft(flameBrand), 15);
            Assert.IsTrue((alice.Stats.AttackTags & SkillTag.Fire) != 0, "the client works the buff into its stats");
            var seen = bob.Others().Single(e => e.Id == alice.PlayerId);
            Assert.AreEqual(1 << flameBrand, seen.State, "others see which slots have a buff running");
            Assert.AreEqual("flame_brand", bob.SkillOf(alice.PlayerId, flameBrand).Id);

            var target = world.SpawnEnemy(Monsters.Shipped.Find("slime"), alice.Position + new Vec2(4, 0));
            session.Send(1, alice.SkillCommand(fireball, new Vec2(1, 0)));
            Assert.IsNull(alice.SkillCommand(fireball, new Vec2(1, 0)), "the cooldown starts on screen at once");
            session.Tick(4);
            var flying = bob.Projectiles().Single();
            Assert.IsTrue(flying.Friendly);
            Assert.AreEqual(SkillTag.Magic | SkillTag.Fire, flying.Tags, "the fireball's tags, flame brand's fire included");

            var bursts = new List<SimEvent>();
            // Where the slime was when the fireball burst: it pounces on afterwards (monster_attacks.csv).
            var struckAt = target.Position;
            for (int i = 0; i < 20; i++)
            {
                if (bursts.Count == 0) struckAt = target.Position;
                session.Tick();
                bursts.AddRange(bob.TakeEvents().Where(e => e.Type == SimEventType.Burst));
            }

            var burst = bursts.Single();
            Assert.AreEqual(alice.PlayerId, burst.Source);
            Assert.AreEqual("fireball", bob.SkillOf(burst.Source, burst.Amount).Id);
            Assert.Less(Vec2.Distance(burst.Position, struckAt), 1.5f);
            Assert.Less(target.Health, Monsters.Shipped.Find("slime").Health);
            Assert.IsEmpty(bob.Projectiles());
        }

        [Test]
        public void PlayersStartWithPotionsAndDrinkThemThroughTheHost()
        {
            var session = new Session();
            var alice = session.Join(1, "앨리스");
            var world = session.Host.World;
            var potion = Gear.Data.FindConsumable("healing_potion");
            session.Tick(2);

            Assert.AreEqual(3, alice.Bag.CountOf(potion), "HostConfig.StarterConsumables");
            Assert.AreSame(potion, alice.QuickConsumable);
            Assert.IsNull(alice.UseConsumableCommand(potion), "nothing to heal at full health");

            // A slime's hit, then a potion.
            world.SpawnEnemy(Monsters.Shipped.Find("slime"), alice.Position + new Vec2(0.9f, 0));
            for (int i = 0; i < World.TicksPerSecond && alice.Health >= alice.MaxHealth; i++) session.Tick();
            Assert.Less(alice.Health, alice.MaxHealth);
            session.Send(1, alice.UseConsumableCommand(potion));
            Assert.IsNull(alice.UseConsumableCommand(potion), "the wait starts on screen at once");
            var events = new List<SimEvent>();
            for (int i = 0; i < 4; i++)
            {
                session.Tick();
                events.AddRange(alice.TakeEvents());
            }

            Assert.AreEqual(2, alice.Bag.CountOf(potion));
            Assert.Greater(alice.ConsumableCooldownLeft, 9);
            Assert.IsTrue(events.Any(e => e.Type == SimEventType.Healed && e.Source == alice.PlayerId));

            world.DropConsumable(potion, alice.Position + new Vec2(3, 0));
            // Others() lags the newest snapshot by the interpolation delay.
            session.Tick(10);
            Assert.AreSame(potion, alice.Others().Single(e => e.Kind == EntityKind.Drop).DropConsumable);
        }

        [Test]
        public void DugTilesReachEveryoneAndLateJoiners()
        {
            var session = new Session();
            var alice = session.Join(1, "앨리스");
            var world = session.Host.World;
            var map = world.Map;
            // The first rock east of the spawn along its row; the row up to it is open floor to walk.
            int y = TileMap.Cell(world.Spawn.Y);
            int x = TileMap.Cell(world.Spawn.X);
            while (!map.IsSolid(x, y)) x++;
            var rock = Tiles.Shipped.Find(map[x, y]).Material;
            Walk(world, world.FindPlayer(alice.PlayerId), TileMap.Center(x - 1, y));
            session.Tick(4);
            var pickaxe = alice.Bag.Items.Single(item => item.Base.IsPickaxe);
            Assert.AreEqual("copper_pickaxe", pickaxe.Base.Id, "everyone starts with one in the bag");
            session.Send(1, alice.EquipCommand(pickaxe.Id));
            session.Tick(2);

            for (int i = 0; i < 10 * World.TicksPerSecond && map.IsSolid(x, y); i++)
            {
                session.Tick(1, c => (Vec2.Zero, new Vec2(1, 0), true));
            }
            session.Tick(2);

            Assert.AreEqual(TileType.Floor, map[x, y]);
            Assert.AreEqual(TileType.Floor, alice.Map[x, y], "sent to whoever is playing");
            Assert.AreEqual(1, alice.Bag.CountOf(rock));
            var bob = session.Join(2, "밥");
            Assert.AreEqual(TileType.Floor, bob.Map[x, y], "and to whoever joins later");

            // Build it back up from stone through the host.
            var stone = Gear.Data.FindMaterial("stone");
            world.DropMaterial(stone, world.FindPlayer(alice.PlayerId).Position);
            session.Tick(2);
            session.Send(1, alice.PlaceCommand(stone));
            session.Tick(2);
            Assert.AreEqual(TileType.Wall, alice.Map[x, y]);
            Assert.AreEqual(TileType.Wall, bob.Map[x, y]);
        }

        [Test]
        public void CraftingGoesThroughTheHost()
        {
            var session = new Session();
            var alice = session.Join(1, "앨리스");
            var host = session.Host.World.FindPlayer(alice.PlayerId);
            var gel = Gear.Data.FindMaterial("slime_gel");
            var potion = Gear.Data.FindConsumable("healing_potion");
            var recipe = Gear.Data.Recipes.Single(r => r.Consumable == potion);
            // Dropped at her feet, so she picks them up at once.
            for (int i = 0; i < 3; i++) session.Host.World.DropMaterial(gel, host.Position);
            session.Tick(2);

            Assert.AreEqual(3, alice.Bag.CountOf(gel));
            Assert.IsTrue(alice.CanCraft(recipe));
            session.Send(1, alice.CraftCommand(recipe));
            session.Tick(2);

            Assert.AreEqual(4, alice.Bag.CountOf(potion), "three to start with and one made");
            Assert.AreEqual(0, alice.Bag.CountOf(gel));
            Assert.IsFalse(alice.CanCraft(recipe));

            session.Host.World.DropMaterial(gel, alice.Position + new Vec2(3, 0));
            session.Tick(10);
            Assert.AreSame(gel, alice.Others().Single(e => e.Kind == EntityKind.Drop).DropMaterial);
        }

        [Test]
        public void OthersSeeTheWeaponInEachPlayersHands()
        {
            var session = new Session();
            var alice = session.Join(1, "앨리스");
            var bob = session.Join(2, "밥");
            session.Tick(4);

            var seen = alice.Others().Single(e => e.IsPlayer);
            Assert.AreEqual("copper_sword", seen.Weapon?.Id, "HostConfig.StarterGear");

            session.Send(2, bob.UnequipCommand(ItemSlot.Weapon));
            session.Tick(4);

            Assert.IsNull(alice.Others().Single(e => e.IsPlayer).Weapon, "empty-handed");
        }

        // The gear sheet has more rows than a byte counts, so what is held and what lies about go as two.
        [Test]
        public void OthersSeeTheShieldAndGearPastAByte()
        {
            var session = new Session();
            var alice = session.Join(1, "앨리스");
            var bob = session.Join(2, "밥", Protocol.Version, "warrior");
            session.Tick(4);
            Assert.IsNull(alice.Others().Single(e => e.IsPlayer).Shield);

            var last = Gear.Data.Bases[Gear.Data.Bases.Count - 1];
            Assert.Greater(Gear.Data.Bases.Count, 256);
            var spear = Gear.Data.Bases.Last(b => b.Slot == ItemSlot.Weapon);
            var player = session.Host.World.FindPlayer(bob.PlayerId);
            session.Host.World.WearForTest(player, Gear.Plain("iron_shield"));
            session.Host.World.WearForTest(player, Gear.Plain(spear.Id));
            session.Host.World.DropItem(Gear.Plain(last.Id), alice.Position + new Vec2(3, 0));
            session.Tick(10);
            var seen = alice.Others().Single(e => e.IsPlayer);
            Assert.AreEqual("iron_shield", seen.Shield?.Id);
            Assert.AreEqual(spear.Id, seen.Weapon?.Id);
            Assert.AreEqual(last.Id, alice.Others().Single(e => e.Kind == EntityKind.Drop).DropBase.Id);
            Assert.AreEqual("iron_shield", bob.Equipment[ItemSlot.Shield].Base.Id, "and the wearer has it in its slot");
        }

        [Test]
        public void OthersSeeSummonedSpiritsUntilTheyLeave()
        {
            var session = new Session();
            var alice = session.Join(1, "앨리스");
            var bob = session.Join(2, "밥", Protocol.Version, "summoner");
            session.Tick(4);

            session.Send(2, bob.SkillCommand(0, Vec2.Zero));
            session.Tick(4);

            var spirits = alice.Others().Where(e => e.Kind == EntityKind.Minion).ToList();
            Assert.AreEqual(2, spirits.Count);
            Assert.IsTrue(spirits.All(e => e.Skill?.Id == "spirits" && !e.IsDead && e.Radius == World.MinionRadius));
            Assert.AreEqual(2, bob.Others().Count(e => e.Kind == EntityKind.Minion), "its player sees them too");

            session.Tick(Classes.Skill("spirits").DurationTicks);
            Assert.IsFalse(alice.Others().Any(e => e.Kind == EntityKind.Minion));
        }

        [Test]
        public void CropsGrowTheSameForEveryone()
        {
            var session = new Session();
            var alice = session.Join(1, "앨리스");
            var world = session.Host.World;
            var mushroom = Tiles.Shipped.Crops.Single(c => c.Id == "mushroom");
            var spore = mushroom.Seed;
            session.Tick(2);

            Assert.AreEqual(2, alice.Bag.CountOf(spore), "HostConfig.StarterMaterials");
            Assert.AreEqual(6, alice.Bag.CountOf(Gear.Data.FindMaterial("torch")), "torches for the dark");
            Assert.AreSame(mushroom, alice.CropFrom(spore));
            session.Send(1, alice.PlantCommand(mushroom));
            session.Tick(2);

            var crop = alice.Crops.Single();
            Assert.AreSame(mushroom, crop.Definition);
            Assert.AreEqual(1, alice.Bag.CountOf(spore));
            var bob = session.Join(2, "밥");
            Assert.AreEqual((crop.X, crop.Y, crop.Grown), (bob.Crops.Single().X, bob.Crops.Single().Y, bob.Crops.Single().Grown),
                "a late joiner gets what is growing");

            world.FindPlayer(alice.PlayerId).Inventory.AddMaterial(Gear.Data.FindMaterial(World.WateringCan));
            session.Send(1, alice.WaterCommand());
            session.Tick(2);
            var hosted = world.Crops.Single();
            Assert.AreEqual((hosted.WetFrom, hosted.WetUntil), (bob.Crops.Single().WetFrom, bob.Crops.Single().WetUntil));
            // A day of play, quickly: the host's world on its own, then a snapshot.
            for (long i = 0; i < Calendar.TicksPerDay / 2; i++) world.Step();
            session.Tick(2);
            Assert.AreEqual(hosted.Growth(world.Tick), alice.Crops.Single().Growth(alice.HostTick), 0.001f, "worked out from the tick, not sent");
            Assert.AreEqual(0.25f, bob.Crops.Single().Growth(bob.HostTick), 0.01f);

            // Alice walks onto it once it is ripe; everyone sees it go. One day's water takes it halfway, so she
            // waters it again for the second.
            for (long i = 0; i < Calendar.TicksPerDay / 2; i++) world.Step();
            session.Send(1, alice.WaterCommand());
            for (long i = 0; i < Calendar.TicksPerDay; i++) world.Step();
            session.Tick(2);
            Assert.IsTrue(alice.Crops.Single().IsRipe(alice.HostTick));
            Walk(world, world.FindPlayer(alice.PlayerId), TileMap.Center(crop.X, crop.Y));
            session.Tick(4);
            Assert.IsEmpty(alice.Crops);
            Assert.IsEmpty(bob.Crops);
            Assert.AreEqual(2, alice.Bag.CountOf(Gear.Data.FindMaterial("mushroom")));
        }

        [Test]
        public void TheClockSleepersAndYourBedReachTheClients()
        {
            var session = new Session();
            var alice = session.Join(1, "앨리스");
            var bob = session.Join(2, "밥");
            var world = session.Host.World;
            session.Tick(2);
            Assert.AreEqual(world.Clock, alice.Clock, 2);
            Assert.IsNull(alice.Bed);

            var player = world.FindPlayer(alice.PlayerId);
            var bed = Gear.Data.FindMaterial("bed");
            player.Inventory.AddMaterial(bed);
            Assert.IsTrue(world.PlaceTile(player.Id, bed));
            var (x, y) = world.BedOf(player).Value;
            for (long i = 0; i < Calendar.TicksPerDay / 24 * 13; i++) world.Step();
            session.Tick(2);
            Assert.AreEqual((x, y), alice.Bed);
            Assert.IsNull(bob.Bed, "only your own");
            Assert.AreEqual(DayPhase.Evening, Calendar.Phase(alice.Clock));
            Assert.IsTrue(alice.CanSleep, "beside the bed in the evening");

            session.Send(1, alice.SleepCommand());
            session.Tick(2);
            Assert.IsTrue(alice.Sleeping);
            Assert.AreEqual(1, bob.Sleepers);
            session.Tick(10);
            bob.AdvanceRenderClock(1);
            Assert.AreEqual(PlayerPhase.Sleeping, bob.Others().Single(e => e.Id == alice.PlayerId).Phase, "others see her lying down");
            session.Send(1, alice.WakeCommand());
            session.Tick(2);
            Assert.IsFalse(alice.Sleeping);
            Assert.AreEqual(0, bob.Sleepers);
        }

        [Test]
        public void WateredCropsAndFoodBuffsReachTheClients()
        {
            var session = new Session();
            var alice = session.Join(1, "앨리스");
            var bob = session.Join(2, "밥");
            var world = session.Host.World;
            var player = world.FindPlayer(alice.PlayerId);
            var mushroom = Tiles.Shipped.Crops.Single(c => c.Id == "mushroom");
            session.Tick(2);
            session.Send(1, alice.PlantCommand(mushroom));
            session.Tick(2);
            Assert.IsFalse(alice.Crops.Single().IsWet(alice.HostTick));

            player.Inventory.AddMaterial(Gear.Data.FindMaterial(World.WateringCan));
            session.Send(1, alice.WaterCommand());
            session.Tick(2);
            var wet = world.Crops.Single();
            Assert.IsTrue(wet.IsWet(world.Tick));
            Assert.AreEqual((true, wet.WetUntil), (bob.Crops.Single().IsWet(bob.HostTick), bob.Crops.Single().WetUntil));
            Assert.IsTrue(alice.TakeEvents().Any(e => e.Type == SimEventType.Watered && e.Source == alice.PlayerId));

            var soup = Gear.Data.FindConsumable("mushroom_soup");
            player.Inventory.AddConsumable(soup);
            // Taking off nothing still marks the bag as changed, so the host sends it with the soup.
            player.Unequip(ItemSlot.Helmet);
            session.Tick(2);
            float before = alice.Stats.MaxHealth;
            byte[] eat = alice.UseConsumableCommand(soup);
            Assert.IsNotNull(eat, "food is eaten even at full health");
            session.Send(1, eat);
            session.Tick(4);
            Assert.AreSame(soup, alice.Food);
            Assert.AreEqual(soup.BuffSeconds, alice.FoodLeft, 0.5f);
            Assert.AreEqual(before * 1.15f, alice.Stats.MaxHealth, 0.01f, "the client works its stats out with the food");
            Assert.IsTrue(alice.TakeEvents().Any(e => e.Type == SimEventType.Ate && e.Amount == Gear.Data.Consumables.ToList().IndexOf(soup)));

            // A resistance potion goes on beside the food (Docs/ElementRework.md 4.1).
            var tonic = Gear.Data.FindConsumable("fire_tonic");
            player.Inventory.AddConsumable(tonic);
            player.Unequip(ItemSlot.Helmet);
            session.Tick(World.Ticks(soup.Cooldown) + 2);
            byte[] drink = alice.UseConsumableCommand(tonic);
            Assert.IsNotNull(drink);
            session.Send(1, drink);
            session.Tick(4);
            Assert.AreSame(tonic, alice.Tonic);
            Assert.AreSame(soup, alice.Food);
            Assert.AreEqual(tonic.BuffSeconds, alice.TonicLeft, 0.5f);
            Assert.AreEqual(15, alice.Stats.ResistFor(SkillTag.Fire));
        }

        [Test]
        public void ClassesChangeBesideAWorkbenchAndSkillsKeepTheirOrder()
        {
            var session = new Session();
            var alice = session.Join(1, "앨리스", Protocol.Version, "warrior");
            var world = session.Host.World;
            var player = world.FindPlayer(alice.PlayerId);
            session.Tick(2);
            int kits = alice.KitVersion;

            session.Send(1, alice.ClassCommand(new[] { Classes.Shipped.Find("fire_mage") }, null));
            session.Tick(2);
            Assert.AreEqual("warrior", alice.Classes.Single().Id, "giving the warrior up away from a workbench changes nothing");
            Assert.Greater(alice.KitVersion, kits, "but the host answers");

            player.Experience = Leveling.TotalFor(25);
            world.Map[TileMap.Cell(player.Position.X) + 1, TileMap.Cell(player.Position.Y)] = TileType.Workbench;
            player.Inventory.AddMaterial(Gear.Data.FindMaterial(World.Coin), ClassRules.ChangeCoins(player.Level));
            var both = new[] { Classes.Shipped.Find("fire_mage"), Classes.Shipped.Find("warrior") };
            foreach (var skill in both.SelectMany(c => c.Skills)) player.SkillRanks[skill] = 1;
            player.InventoryVersion++;
            // Indexes into every skill the two have: the pyromancer's eleven (fireball 0, flame_brand 1, ...), then the
            // knight's (shield_bash 11, block_stance 12, ...).
            session.Send(1, alice.ClassCommand(both, new[] { 12, 11, 1, 0 }));
            session.Tick(4);
            CollectionAssert.AreEqual(new[] { "block_stance", "shield_bash", "flame_brand", "fireball", "fire_ring", "burning_ground", "taunt", "charge" },
                alice.Skills.Select(s => s.Id));
            CollectionAssert.AreEqual(player.Skills, alice.Skills);
            CollectionAssert.AreEqual(new[] { "fire_mage", "warrior" }, alice.ClassesOf(alice.PlayerId).Select(c => c.Id), "the roster too");

            // Coming back with the same character, classes and order keeps them.
            var bob = new WorldClient("key2", "밥", Monsters.Shipped, Bosses.Shipped, Gear.Data, Classes.Shipped, new[] { "fire_mage", "warrior" }, Tiles.Shipped)
            {
                JoinSkillOrder = new[] { 12, 11, 1, 0 },
                Character = alice.SaveCharacter(),
            };
            session.Host.Receive(2, bob.JoinMessage());
            session.Host.Tick();
            foreach (var message in session.Host.TakeOutgoing().Where(m => m.Connection == 2)) bob.Receive(message.Data);
            CollectionAssert.AreEqual(new[] { "block_stance", "shield_bash", "flame_brand", "fireball", "fire_ring", "burning_ground", "taunt", "charge" },
                bob.Skills.Select(s => s.Id));
        }

        [Test]
        public void AutoSkillsAndSkillSetsReachTheClientAndComeBackWithTheCharacter()
        {
            var session = new Session();
            var alice = session.Join(1, "앨리스", Protocol.Version, "warrior", "fire_mage");
            session.Teach(alice);
            var block = Classes.Skill("block_stance");
            session.Send(1, alice.AutoSkillCommand(block, true));
            session.Send(1, alice.AutoSkillCommand(Classes.Skill("shield_bash"), true));
            session.Send(1, alice.SaveSkillSetCommand(1));
            session.Tick(4);
            var host = session.Host.World.FindPlayer(alice.PlayerId);
            Assert.IsTrue(host.IsAuto(block));
            Assert.IsTrue(alice.IsAuto(block), "the client hears it in the kit");
            Assert.IsFalse(alice.IsAuto(Classes.Skill("shield_bash")), "an attack never");
            Assert.IsNull(alice.SkillSets[0]);
            CollectionAssert.AreEqual(host.Skills, alice.SkillSets[1].Slots);
            Assert.IsFalse(alice.InCombat);

            session.Send(1, alice.AutoSkillCommand(block, false));
            session.Send(1, alice.LoadSkillSetCommand(1));
            session.Tick(4);
            Assert.IsTrue(alice.IsAuto(block), "the set loaded brings its toggles back");

            var bob = new WorldClient("key2", "밥", Monsters.Shipped, Bosses.Shipped, Gear.Data, Classes.Shipped, new[] { "warrior", "fire_mage" }, Tiles.Shipped)
            {
                JoinSkillOrder = alice.SkillOrder,
                Character = alice.SaveCharacter(),
            };
            session.Host.Receive(2, bob.JoinMessage());
            session.Host.Tick();
            foreach (var message in session.Host.TakeOutgoing().Where(m => m.Connection == 2)) bob.Receive(message.Data);
            Assert.IsTrue(bob.IsAuto(block), "the toggle comes back with the character");
            Assert.IsNotNull(bob.SkillSets[1]);
        }

        [Test]
        public void SkillsAreLearnedThroughTheHostAndSaved()
        {
            var session = new Session();
            var alice = session.Join(1, "앨리스", Protocol.Version, "warrior");
            var bob = session.Join(2, "밥");
            var player = session.Host.World.FindPlayer(alice.PlayerId);
            session.Tick(2);
            Assert.AreEqual(0, alice.SkillPoints);
            Assert.AreEqual(1, alice.RankOf(Classes.Skill("shield_bash")));
            Assert.IsFalse(alice.CanRaise(Classes.Skill("block_stance")));

            player.Experience = Leveling.TotalFor(4);
            session.Tick(2);
            Assert.AreEqual(3, alice.SkillPoints);
            Assert.IsTrue(alice.CanRaise(Classes.Skill("block_stance")));
            Assert.IsFalse(alice.CanRaise(Classes.Skill("taunt")), "level 5");
            session.Send(1, alice.LearnSkillCommand(Classes.Skill("block_stance")));
            session.Tick(2);

            Assert.AreEqual(1, alice.RankOf(Classes.Skill("block_stance")));
            Assert.AreEqual(2, alice.SkillPoints);
            CollectionAssert.AreEqual(new[] { "shield_bash", "block_stance" }, alice.Skills.Select(s => s.Id), "the host's new slot reached the client");
            session.Send(1, alice.SkillCommand(1, Vec2.Zero));
            session.Tick(2);
            Assert.AreEqual("block_stance", bob.SkillOf(alice.PlayerId, 1).Id, "others learn the slot from the skill used");

            var saved = CharacterSave.Read(alice.SaveCharacter(), Gear.Data);
            CollectionAssert.Contains(saved.SkillRanks, ("block_stance", 1));
        }

        [Test]
        public void APlayerWithABedIsWelcomedWithTheWorldsSpawn()
        {
            var session = new Session();
            var alice = session.Join(1, "앨리스");
            var world = session.Host.World;
            var player = world.FindPlayer(alice.PlayerId);
            int bx = TileMap.Cell(world.Spawn.X) + 2;
            int by = TileMap.Cell(world.Spawn.Y) + 2;
            player.Inventory.AddMaterial(Gear.Data.FindMaterial("bed"));
            Walk(world, player, TileMap.Center(bx, by - 1));
            world.MovePlayer(player.Id, player.Position, new Vec2(0, 1), 1);
            Assert.IsTrue(world.PlaceTile(player.Id, Gear.Data.FindMaterial("bed")));
            session.Host.Disconnect(1);
            session.Clients.Remove(1);

            var again = session.Join(3, "앨리스");
            session.Tick(4);
            Assert.AreEqual(world.Spawn, again.Spawn, "the guide measures from the spawn, not the bed");
            Assert.Less(Vec2.Distance(again.Position, TileMap.Center(bx, by)), 1.6f, "but the player stands by the bed");
        }

        [Test]
        public void LeavingRemovesThePlayerForEveryone()
        {
            var session = new Session();
            var alice = session.Join(1, "앨리스");
            var bob = session.Join(2, "밥");
            session.Tick(4);

            session.Host.Disconnect(2);
            session.Clients.Remove(2);
            session.Tick(10);

            Assert.IsNull(session.Host.World.FindPlayer(bob.PlayerId));
            CollectionAssert.AreEqual(new[] { "앨리스" }, alice.Names.Values);
            Assert.IsFalse(alice.Others().Any(e => e.Id == bob.PlayerId));
        }

        [Test]
        public void SnapshotsOnlyCarryEnemiesNearTheViewer()
        {
            var session = new Session(new HostConfig { ViewRange = 10 });
            var alice = session.Join(1, "앨리스");
            var world = session.Host.World;
            var near = world.SpawnEnemy(Monsters.Shipped.Find("slime"), world.Spawn + new Vec2(3, 0));
            var far = world.SpawnEnemy(Monsters.Shipped.Find("slime"), world.Spawn + new Vec2(30, 0));

            session.Tick(10);

            var seen = alice.Others().Select(e => e.Id).ToList();
            CollectionAssert.Contains(seen, near.Id);
            CollectionAssert.DoesNotContain(seen, far.Id);
        }

        [Test]
        public void SnapshotsStayInsideOnePacketInABigFight()
        {
            var session = new Session();
            session.Join(1, "앨리스");
            var host = session.Host;
            for (int i = 0; i < 60; i++) host.World.SpawnEnemy(Monsters.Shipped.Find("slime"), host.World.Spawn + Vec2.FromAngle(i) * 1.2f);
            host.World.SetAttacking(host.World.Players[0].Id, true);

            int largest = 0;
            for (int tick = 0; tick < 60; tick++)
            {
                host.Tick();
                foreach (var message in host.TakeOutgoing()) largest = System.Math.Max(largest, message.Data.Length);
            }

            Assert.LessOrEqual(largest, 1200);
        }

        // Puts a player somewhere on the host at once, in steps the host accepts; its client is corrected after.
        static void Walk(World world, Player player, Vec2 to)
        {
            for (int i = 0; i < 100 && Vec2.Distance(player.Position, to) > 0.001f; i++)
            {
                var step = (to - player.Position).ClampLength(2);
                Assert.IsTrue(world.MovePlayer(player.Id, player.Position + step, step, 10));
            }
        }

        [Test]
        public void SnapshotsStayInsideOnePacketInABossFight()
        {
            // Strong gear, so the four of them get the boss through its phases while slimes crowd in, and every skill
            // used as soon as it is ready for fireballs and bursts on top.
            var session = new Session(new HostConfig { StarterGear = new[] { "obsidian_sword", "obsidian_armor" } }, Bosses.Shipped);
            var host = session.Host;
            var world = host.World;
            var boss = world.Bosses.First(b => b.Definition == Bosses.Shipped.Bosses[0]);
            for (ulong i = 1; i <= 4; i++) session.Join(i, "플레이어" + i, Protocol.Version, i % 2 == 0 ? "warrior" : "fire_mage", i % 2 == 0 ? "fire_mage" : "warrior");
            for (int i = 0; i < 4; i++) Walk(world, world.Players[i], boss.Home + Vec2.FromAngle(i * 1.6f) * 2.5f);
            for (int i = 0; i < 40; i++) world.SpawnEnemy(Monsters.Shipped.Find("slime"), boss.Home + Vec2.FromAngle(i) * 6);
            for (int i = 0; i < 30; i++) world.DropItem(Gear.Plain("iron_sword"), boss.Home + Vec2.FromAngle(i) * 3);

            int largest = 0;
            var seen = new HashSet<SimEventType>();
            for (int tick = 0; tick < 60 * World.TicksPerSecond && world.Bosses.Count > 0; tick++)
            {
                foreach (var player in world.Players)
                {
                    world.MovePlayer(player.Id, player.Position, boss.Position - player.Position, 1);
                    world.SetAttacking(player.Id, true);
                    for (int slot = 0; slot < player.Skills.Count; slot++) world.UseSkill(player.Id, slot, boss.Position - player.Position);
                }
                host.Tick();
                foreach (var message in host.TakeOutgoing())
                {
                    largest = Math.Max(largest, message.Data.Length);
                    if (Protocol.TypeOf(message.Data) == MessageType.Snapshot)
                    {
                        foreach (var e in SnapshotMessage.Decode(message.Data).Events) seen.Add(e.Type);
                    }
                }
            }

            Assert.LessOrEqual(largest, 1200);
            Assert.IsTrue(seen.Contains(SimEventType.Burst));
            Assert.IsTrue(seen.Contains(SimEventType.PhaseChanged), $"the fight got far enough to matter: boss {(world.Bosses.Count > 0 ? world.Bosses[0].Health + "/" + world.Bosses[0].MaxHealth + " phase " + world.Bosses[0].Phase + " " + world.Bosses[0].State : "gone")}, players {string.Join(",", world.Players.Select(p => p.Health))}, events {string.Join(",", seen)}");
        }

        // Two packs on four players (2026-11-22, Docs/WorldRework.md 상한): a snapshot carries more than the old 20
        // entities, the nearest monsters always among them, and never comes past one packet.
        [Test]
        public void SnapshotsStayInsideOnePacketWithTwoPacksOnFourPlayers()
        {
            var session = new Session(new HostConfig { StarterGear = new[] { "obsidian_sword", "obsidian_armor" } });
            var host = session.Host;
            var world = host.World;
            var clients = Enumerable.Range(1, 4).Select(i => session.Join((ulong)i, "플레이어" + i, Protocol.Version, i % 2 == 0 ? "warrior" : "fire_mage")).ToList();
            var centre = world.Players[0].Position;
            for (int i = 0; i < 4; i++) Walk(world, world.Players[i], centre + Vec2.FromAngle(i * 1.6f) * 1.5f);
            // Two packs of eight with two more for each player past the first: 14 each, as World.UpdatePacks makes them.
            int each = 8 + World.PackExtraPerPlayer * 3;
            var kinds = new[] { "slime", "cave_beetle", "spore_shooter", "myconid" };
            for (int i = 0; i < 2 * each; i++)
            {
                var enemy = world.SpawnEnemy(Monsters.Shipped.Find(kinds[i % kinds.Length]), centre + Vec2.FromAngle(i * 0.45f) * (4 + i % 5));
                enemy.MaxHealth = enemy.Health = 5000;
            }

            int largest = 0, most = 0;
            for (int tick = 0; tick < 10 * World.TicksPerSecond; tick++)
            {
                foreach (var player in world.Players)
                {
                    world.SetAttacking(player.Id, true);
                    for (int slot = 0; slot < player.Skills.Count; slot++) world.UseSkill(player.Id, slot, new Vec2(1, 0));
                }
                host.Tick();
                foreach (var message in host.TakeOutgoing())
                {
                    largest = Math.Max(largest, message.Data.Length);
                    if (Protocol.TypeOf(message.Data) != MessageType.Snapshot) continue;
                    var snapshot = SnapshotMessage.Decode(message.Data);
                    most = Math.Max(most, snapshot.Entities.Count);
                    // Whatever was left out was further than everything sent.
                    var viewer = world.Players.First(p => message.Connection == (ulong)(world.Players.ToList().IndexOf(p) + 1));
                    var sent = snapshot.Entities.Where(e => e.Kind == EntityKind.Monster).Select(e => e.Id).ToHashSet();
                    if (sent.Count == 0) continue;
                    float furthestSent = world.Enemies.Where(e => sent.Contains(e.Id)).Max(e => Vec2.Distance(e.Position, viewer.Position));
                    Assert.IsFalse(world.Enemies.Any(e => !sent.Contains(e.Id) && !e.Away && Vec2.Distance(e.Position, viewer.Position) < furthestSent - 0.5f),
                        "the nearest monsters are sent");
                }
            }
            Assert.LessOrEqual(largest, 1200);
            Assert.Greater(most, 20, "more than the old twenty entities when they fit");
        }

        [Test]
        public void ClientsSeeAFinisherNamedASecondBeforeItsTelegraph()
        {
            // 2026-11-29 (Docs/BossFinishers.md 결정): the host's boss stands named (BossState.Announce) for a second,
            // and the client's name card and gathering go by that state, so every screen shows it at the host's time.
            var session = new Session(bosses: Bosses.Shipped);
            var alice = session.Join(1, "앨리스");
            var world = session.Host.World;
            var boss = world.Bosses.First(b => b.Definition.Id == "cave_warden");
            Walk(world, world.FindPlayer(alice.PlayerId), boss.Home + new Vec2(0, -4));
            for (int i = 0; i < World.TicksPerSecond && boss.State == BossState.Dormant; i++) session.Tick();
            boss.Phase = 2;
            Assert.IsTrue(world.ForceAttack(boss, "rockfall", announce: true));
            session.Tick();
            var seen = alice.Others().Single(e => e.Kind == EntityKind.Boss);
            Assert.AreEqual(BossState.Announce, seen.BossState);
            Assert.AreEqual("rockfall", seen.BossAttack.Id);
            Assert.AreEqual(0, alice.Hazards().Count, "nothing on the floor yet");
            long named = world.Tick;
            while (boss.State == BossState.Announce && world.Tick - named < 3 * World.TicksPerSecond)
            {
                session.Tick();
                Assert.IsTrue(alice.Others().Single(e => e.Kind == EntityKind.Boss).BossState is BossState.Announce or BossState.Telegraph);
            }
            Assert.AreEqual(World.Ticks(World.AnnounceSeconds), world.Tick - named + 1, 1, "named a second on the host");
            for (int i = 0; i < 5 && alice.Others().Single(e => e.Kind == EntityKind.Boss).BossState == BossState.Announce; i++) session.Tick();
            Assert.AreEqual(BossState.Telegraph, alice.Others().Single(e => e.Kind == EntityKind.Boss).BossState, "and on the client as the next snapshot comes");
            Assert.Greater(alice.Hazards().Count, 0, "then laid");
        }

        [Test]
        public void ClientsSeeTheBossAndItsTelegraphsCountingDown()
        {
            var session = new Session(bosses: Bosses.Shipped);
            var alice = session.Join(1, "앨리스");
            var world = session.Host.World;
            var boss = world.Bosses.First(b => b.Definition == Bosses.Shipped.Bosses[0]);
            Walk(world, world.FindPlayer(alice.PlayerId), boss.Home + new Vec2(0, -4));

            var progress = new List<float>();
            for (int i = 0; i < 5 * World.TicksPerSecond && progress.Count < 5; i++)
            {
                session.Tick();
                var hazards = alice.Hazards();
                if (hazards.Count > 0) progress.Add(hazards[0].Progress);
            }

            var seenBoss = alice.Others().Single(e => e.Kind == EntityKind.Boss);
            Assert.AreEqual(boss.Definition, seenBoss.Boss);
            Assert.AreNotEqual(BossState.Dormant, seenBoss.BossState);
            Assert.AreEqual(5, progress.Count, "a telegraph showed up");
            Assert.That(progress, Is.Ordered);
            Assert.Greater(progress[4], progress[0]);
        }

        [Test]
        public void ProjectilesAreDrawnWhereTheyAreNow()
        {
            var client = new WorldClient("key", "앨리스", Monsters.Shipped, Bosses.Shipped);
            client.Receive(new WelcomeMessage(1, 7, 32, 32, new Vec2(5, 5)).Encode());
            client.Receive(new SnapshotMessage(
                100,
                new SelfState(0, new Vec2(5, 5), 100, 100, 5),
                new EntityState[0],
                new[] { new ProjectileState(3, new Vec2(10, 10), new Vec2(6, 0), 0.3f) },
                new HazardState[0],
                new SimEvent[0]).Encode());

            client.AdvanceRenderClock(0.1f);
            Assert.AreEqual(10.6f, client.Projectiles().Single().Position.X, 0.02f);

            // Without news from the host, the guess stops after a quarter of a second.
            client.AdvanceRenderClock(1);
            Assert.AreEqual(11.5f, client.Projectiles().Single().Position.X, 0.02f);
        }

        [Test]
        public void ItemsSurviveEncodingWithAffixesSocketsAndRunewords()
        {
            var sword = Gear.Plain("copper_sword", 2, Rarity.Common, Gear.Affix("sharp", 2));
            sword.TryInsertRune(0, Gear.Data.FindRune("wind"), Gear.Data.Runewords);
            sword.TryInsertRune(1, Gear.Data.FindRune("spark"), Gear.Data.Runewords);
            var bag = new Inventory();
            bag.TryAdd(sword);
            bag.TryAdd(Gear.Plain("iron_armor", 1, Rarity.Rare, Gear.Affix("sturdy", 3), Gear.Affix("giant", 5)));
            bag.AddRune(Gear.Data.FindRune("star"), 3);
            var equipment = new Equipment();
            equipment.Equip(Gear.Plain("copper_ring"));

            var decoded = InventoryMessage.Decode(new InventoryMessage(equipment, bag).Encode(Gear.Data), Gear.Data);

            Assert.AreEqual(2, decoded.Bag.Items.Count);
            CollectionAssert.AreEqual(ItemText.Describe(bag.Items[0]), ItemText.Describe(decoded.Bag.Items[0]));
            CollectionAssert.AreEqual(ItemText.Describe(bag.Items[1]), ItemText.Describe(decoded.Bag.Items[1]));
            Assert.AreEqual("storm", decoded.Bag.Items[0].Runeword?.Id);
            Assert.AreEqual(3, decoded.Bag.CountOf(Gear.Data.FindRune("star")));
            Assert.AreEqual("copper_ring", decoded.Equipment[ItemSlot.Ring].Base.Id);
            Assert.IsNull(decoded.Equipment[ItemSlot.Weapon]);
        }

        [Test]
        public void ClientsLearnTheirGearAndWhatTheyPickUp()
        {
            var session = new Session();
            var alice = session.Join(1, "앨리스");
            session.Tick();

            var host = session.Host.World.FindPlayer(alice.PlayerId);
            Assert.AreEqual("copper_sword", alice.Equipment[ItemSlot.Weapon].Base.Id);
            Assert.AreEqual(host.Stats.Damage, alice.Stats.Damage);
            alice.TakeAcquired();

            session.Host.World.DropItem(Gear.Plain("iron_sword"), host.Position);
            session.Host.World.DropRune(Gear.Data.FindRune("ember"), host.Position);
            session.Tick(2);

            Assert.AreEqual("iron_sword", alice.Bag.Items.Single(item => !item.Base.IsPickaxe).Base.Id);
            CollectionAssert.AreEquivalent(new[] { "획득: [일반] 철 검", "획득: 불씨 룬" }, alice.TakeAcquired());
        }

        [Test]
        public void GearCommandsGoThroughTheHost()
        {
            var session = new Session();
            var alice = session.Join(1, "앨리스");
            var world = session.Host.World;
            var player = world.FindPlayer(alice.PlayerId);
            world.DropItem(Gear.Plain("iron_sword", sockets: 1), player.Position);
            world.DropRune(Gear.Data.FindRune("earth"), player.Position);
            session.Tick(2);
            var iron = alice.Bag.Items.Single(item => !item.Base.IsPickaxe);
            world.GainExperience(player, Leveling.TotalFor(iron.Base.RequiredLevel));

            session.Host.Receive(1, alice.EquipCommand(iron.Id));
            session.Tick();
            Assert.AreEqual(iron.Id, alice.Equipment[ItemSlot.Weapon].Id);
            Assert.AreEqual("copper_sword", alice.Bag.Items.Single(item => !item.Base.IsPickaxe).Base.Id);

            session.Host.Receive(1, alice.InsertRuneCommand(iron.Id, Gear.Data.FindRune("earth")));
            session.Tick();
            Assert.AreEqual("earth", alice.Equipment[ItemSlot.Weapon].Sockets[0].Id);
            Assert.AreEqual((9 + 4) * (1 + Leveling.DamageAt(player.Level) / 100f), alice.Stats.Damage, 0.001f, "the earth rune adds 4 to a weapon, and the level its share");
            Assert.AreEqual(player.Stats.Damage, alice.Stats.Damage);

            var copper = alice.Bag.Items.Single(item => !item.Base.IsPickaxe);
            session.Host.Receive(1, alice.DiscardCommand(copper.Id));
            // Others are drawn a few ticks in the past, so wait for the drop to reach that point.
            session.Tick(10);
            Assert.AreEqual(0, alice.Bag.Items.Count(item => !item.Base.IsPickaxe));
            var drop = alice.Others().Single(e => e.Kind == EntityKind.Drop);
            Assert.AreEqual("copper_sword", drop.DropBase.Id);
            Assert.AreEqual(Rarity.Common, drop.DropRarity);

            session.Host.Receive(1, alice.UnequipCommand(ItemSlot.Weapon));
            session.Tick();
            Assert.IsNull(alice.Equipment[ItemSlot.Weapon]);
            Assert.AreEqual(iron.Id, alice.Bag.Items.Single(item => !item.Base.IsPickaxe).Id);
        }

        [Test]
        public void GarbledMessagesAreIgnored()
        {
            var session = new Session();
            var alice = session.Join(1, "앨리스");
            var random = new GameRandom(5);

            Assert.DoesNotThrow(() =>
            {
                session.Host.Receive(1, new byte[] { (byte)MessageType.Input, 1, 2 });
                session.Host.Receive(1, new byte[0]);
                session.Host.Receive(9, new byte[] { (byte)MessageType.Join, 200 });
                alice.Receive(new byte[] { (byte)MessageType.Snapshot, 1 });
                for (int i = 0; i < 200; i++)
                {
                    var noise = new byte[random.Next(1, 40)];
                    for (int b = 0; b < noise.Length; b++) noise[b] = (byte)random.Next(256);
                    session.Host.Receive(1, noise);
                    alice.Receive(noise);
                }
                session.Tick(2);
            });
        }
    
        [Test]
        public void MachinesGoOnlyWhenTheyChangeAndManyMoreThanTheCapReachTheClient()
        {
            // 2026-11-09, Docs/Automation.md 통신: a still base costs nothing, and a big one is not cut off at the cap.
            var session = new Session();
            var alice = session.Join(1, "앨리스");
            var world = session.Host.World;
            var player = world.FindPlayer(alice.PlayerId);
            int px = TileMap.Cell(player.Position.X), py = TileMap.Cell(player.Position.Y);
            int built = 0;
            for (int dy = -6; dy <= 6 && built < 100; dy++)
            {
                for (int dx = -6; dx <= 6 && built < 100; dx++)
                {
                    if (Math.Abs(dx) <= 1 && Math.Abs(dy) <= 1) continue;
                    world.Build(px + dx, py + dy, TileType.Conveyor);
                    built++;
                }
            }
            session.Tick(8);
            Assert.AreEqual(100, alice.Machines().Count, "all hundred, past the sixty a message holds");

            // Still: the next round (machines go every MachineInterval ticks) sends no machine message, until the refresh.
            var later = new List<Outgoing>();
            for (int i = 0; i < 6; i++)
            {
                session.Host.Tick();
                later.AddRange(session.Host.TakeOutgoing());
            }
            Assert.IsFalse(later.Any(m => Protocol.TypeOf(m.Data) == MessageType.Machines), "nothing changed, nothing sent");
            foreach (var message in later) alice.Receive(message.Data);
            session.Tick((int)(1.1f * World.TicksPerSecond));
            Assert.AreEqual(100, alice.Machines().Count, "the refresh keeps them all in view");
        }

        // A mark no one laid (a steam vent's burst, an icicle) landing reaches the client that sees it (2026-11-25, the
        // B4 web check: the burst's Impact named no entity, so the host never sent it and the column of steam never
        // showed).
        [Test]
        public void AVentsBurstReachesTheClientThatSeesIt()
        {
            var session = new Session();
            var alice = session.Join(1, "앨리스");
            session.Tick(2);
            var world = session.Host.World;
            var player = world.Players[0];
            int px = TileMap.Cell(player.Position.X), py = TileMap.Cell(player.Position.Y);
            world.Build(px + 3, py, TileType.SteamVent);
            var hazard = world.PuffVent(px + 3, py);
            alice.TakeEvents();
            var landed = new List<SimEvent>();
            for (int i = 0; i < 2 * World.TicksPerSecond; i++)
            {
                session.Tick();
                landed.AddRange(alice.TakeEvents().Where(e => e.Type == SimEventType.Impact));
            }
            Assert.IsTrue(landed.Any(e => e.Target == hazard.Id), $"impacts seen: {string.Join(", ", landed.Select(e => e.Source + ":" + e.Target))}");
        }
    }
}
