using System;
using System.IO;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // The shared base of the endgame bosses (N4 and N7, Docs/EndgameBosses.md 4절, Docs/Bosses.md "도는 선"): lines that
    // turn about a boss, harmless while it winds up, striking whoever they touch and passing over whoever rolls; turned
    // back after a shake and hurried; and plates that hold the line of their number while someone stands on them.
    public class BossSweepTests
    {
        static readonly Vec2 Spawn = TileMap.Center(20, 5);
        static readonly Vec2 Home = TileMap.Center(20, 26);

        static void Walk(World world, Player player, Vec2 to)
        {
            for (int i = 0; i < 200 && Vec2.Distance(player.Position, to) > 0.001f; i++)
                Assert.IsTrue(world.MovePlayer(player.Id, player.Position + (to - player.Position).ClampLength(1.2f), player.Facing, 10));
        }

        static BossData Sheet(string props, params string[] attacks) => Bosses.Parse(
            Bosses.BossesHeader.TrimEnd('\n') + ",tempo,finisher_rest,edge,props,rage\n" + $"dummy,허수아비,100000,50,0,2,1,66|33,1,3,100,,,,{props},\n",
            Bosses.AttacksHeader.TrimEnd('\n') + ",warn,pool,follow,boost,pull\n" + string.Concat(attacks.Select(a => "dummy," + a + "\n")));

        static BossDefinition Dummy(string props, params string[] attacks)
        {
            var data = Sheet(props, attacks);
            Assert.IsTrue(data.Success, string.Join("\n", data.Errors));
            return data.Find("dummy");
        }

        static string Hands(string id = "hands", string count = "1", string speed = "45", string spread = "20", string damage = "10", string angle = "", string length = "8", string width = "0.8") =>
            string.Join(",", id, id, "", "sweep", "nearest", "1", damage, "", length, angle, width, count, spread, speed, "1", "0", "", "", "", "", "", "");

        static readonly string Idle = string.Join(",", "idle", "idle", "", "circle", "nearest", "9", "1", "0.5", "", "", "", "1", "", "", "9", "1", "", "", "", "", "", "");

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

        static float Degrees(Hazard line) => line.Direction.Angle * 180 / MathF.PI;

        static float Turned(float from, float to) => MathF.IEEERemainder(to - from, 360);

        static Hazard Line(World world, int hand = 1) => world.Hazards.Single(h => h.Shape == HazardShape.Sweep && h.Hand == hand);

        [Test]
        public void ItLiesStillAndHarmlessWhileTheBossWindsUpThenTurnsAtItsSpeed()
        {
            var (world, boss, player) = Awake(Dummy("", Hands(), Idle), Home + new Vec2(0, -5));
            Assert.IsTrue(world.ForceAttack(boss, "hands"));
            world.Step();
            float health = player.Health;
            float start = Degrees(Line(world));
            Assert.AreEqual(-90, start, 1, "it is laid toward its target");
            Run(world, 0.85f);
            Assert.AreEqual(start, Degrees(Line(world)), 0.01f);
            Assert.AreEqual(health, player.Health);
            Run(world, 0.15f);
            Assert.Less(player.Health, health, "who stays on it is struck as it goes live");
            float live = Degrees(Line(world));
            Run(world, 2);
            Assert.AreEqual(90, Turned(live, Degrees(Line(world))), 3);
        }

        [Test]
        public void ItStrikesOnceAsItPassesAndAgainOnlyAfterAWhile()
        {
            var (world, boss, player) = Awake(Dummy("", Hands(speed: "90", spread: "8"), Idle), Home + new Vec2(0, -5));
            world.ForceAttack(boss, "hands");
            world.Step();
            // A quarter of a turn on: it comes a second after it goes live.
            Walk(world, player, Home + new Vec2(5, 0));
            int hits = 0;
            float last = player.Health;
            for (int i = 0; i < World.Ticks(5.5f); i++)
            {
                world.Step();
                if (player.Health < last) hits++;
                last = player.Health;
            }
            Assert.AreEqual(1, hits);
        }

        [Test]
        public void AFastLineJumpsOverNoOne()
        {
            var (world, boss, player) = Awake(Dummy("", Hands(speed: "180", spread: "4", length: "9", width: "0.2"), Idle), Home + new Vec2(0, -5));
            for (int k = 0; k < 6; k++)
            {
                Walk(world, player, Home + new Vec2(0, -5));
                world.ForceAttack(boss, "hands");
                world.Step();
                Walk(world, player, Home + Vec2.FromAngle((10 + k * 0.7f) * MathF.PI / 180) * 8.5f);
                float health = player.Health;
                Run(world, 2);
                Assert.Less(player.Health, health, $"{k}");
                world.EndSweeps(boss);
                Run(world, 3);
            }
        }

        [Test]
        public void SeveralLieEvenlyRoundOrAsFarApartAsTheSheetSays()
        {
            var (world, boss, _) = Awake(Dummy("", Hands(count: "3"), Hands("pair", count: "2", angle: "40", speed: "-30"), Idle), Home + new Vec2(0, -5));
            world.ForceAttack(boss, "hands");
            world.Step();
            Assert.AreEqual(120, MathF.Abs(Turned(Degrees(Line(world, 1)), Degrees(Line(world, 2)))), 0.1f);
            Run(world, 1.2f);
            world.ForceAttack(boss, "pair");
            world.Step();
            // Numbered on from those still turning, and turning the other way round.
            Assert.AreEqual(5, world.SweepsOf(boss).Count());
            Assert.AreEqual(40, Turned(Degrees(Line(world, 4)), Degrees(Line(world, 5))), 0.1f);
            float three = Degrees(Line(world, 1)), four = Degrees(Line(world, 4));
            Run(world, 1.5f);
            Assert.Greater(Turned(three, Degrees(Line(world, 1))), 0);
            Assert.Less(Turned(four, Degrees(Line(world, 4))), 0);
            // Laid again it starts over rather than doubling.
            world.ForceAttack(boss, "pair");
            world.Step();
            Assert.AreEqual(5, world.SweepsOf(boss).Count());
        }

        [Test]
        public void TurnedBackItShakesFirstAndHurriedItGoesFaster()
        {
            var (world, boss, _) = Awake(Dummy("", Hands(), Idle), Home + new Vec2(0, -5));
            world.ForceAttack(boss, "hands");
            Run(world, 2);
            world.ReverseSweeps(boss);
            float at = Degrees(Line(world));
            Run(world, World.SweepShake - 0.1f);
            Assert.AreEqual(at, Degrees(Line(world)), 0.01f);
            Run(world, 1.1f);
            Assert.AreEqual(-45, Turned(at, Degrees(Line(world))), 3);
            world.HurrySweeps(boss, 2);
            at = Degrees(Line(world));
            Run(world, 1);
            Assert.AreEqual(-90, Turned(at, Degrees(Line(world))), 3);
        }

        [Test]
        public void SomeoneOnAPlateHoldsTheLineOfItsNumberAndItStillCuts()
        {
            var (world, boss, player) = Awake(Dummy("1:plate*2", Hands(count: "2"), Idle), Home + new Vec2(0, -5));
            var plates = world.Props.Where(p => p.Kind == PropKind.Plate).OrderBy(p => p.Order).ToList();
            CollectionAssert.AreEqual(new[] { 1, 2 }, plates.Select(p => p.Order));
            world.ForceAttack(boss, "hands");
            Run(world, 1.2f);
            Walk(world, player, plates[1].Position);
            world.Step();
            Assert.IsTrue(plates[1].Lit);
            Assert.IsFalse(plates[0].Lit);
            Assert.AreEqual(2 << 1 | 1, world.PropMark(plates[1], player), "everyone is told which line it holds");
            float one = Degrees(Line(world, 1)), two = Degrees(Line(world, 2));
            Run(world, 0.5f);
            Assert.AreEqual(two, Degrees(Line(world, 2)), 0.01f);
            Assert.AreEqual(22.5f, Turned(one, Degrees(Line(world, 1))), 3);
            Assert.IsTrue(world.SweepOf(Line(world, 2)).Held);
            // Off it, the line goes on.
            Walk(world, player, plates[1].Position + new Vec2(0, 1.5f));
            Run(world, 0.5f);
            Assert.IsFalse(plates[1].Lit);
            Assert.Greater(Turned(two, Degrees(Line(world, 2))), 10);
        }

        [Test]
        public void ItIsGoneAtItsEndAndTheBossGoesOnMeanwhile()
        {
            var (world, boss, _) = Awake(Dummy("", Hands(spread: "2"), Idle), Home + new Vec2(0, -5));
            world.ForceAttack(boss, "hands");
            Run(world, 2.9f);
            Assert.AreEqual(1, world.SweepsOf(boss).Count());
            Run(world, 0.2f);
            Assert.AreEqual(0, world.SweepsOf(boss).Count());
        }

        [Test]
        public void TheWireCarriesHowItTurnsSoTheScreenShowsWhereItWillBe()
        {
            var (world, boss, _) = Awake(Dummy("", Hands(), Idle), Home + new Vec2(0, -5));
            world.ForceAttack(boss, "hands");
            Run(world, 0.5f);
            foreach (float wait in new[] { 0f, 1f, 0f })
            {
                Run(world, wait);
                var sent = world.SweepOf(Line(world));
                using var stream = new MemoryStream();
                using (var w = new BinaryWriter(stream, System.Text.Encoding.UTF8, true)) sent.Write(w);
                stream.Position = 0;
                var read = SweepState.Read(new BinaryReader(stream));
                Assert.AreEqual(sent.Live, read.Live);
                // Ten ticks on, through the moment it starts to turn (or turns back).
                Run(world, World.TickSeconds * 14);
                Assert.AreEqual(0, Turned(read.AngleAfter(14), Degrees(Line(world))), 2.5f);
                world.ReverseSweeps(boss);
            }
        }

        [Test]
        public void BotsLookAheadAlongTheTurn()
        {
            var (world, boss, _) = Awake(Dummy("", Hands(), Idle), Home + new Vec2(0, -5));
            world.ForceAttack(boss, "hands");
            world.Step();
            var line = Line(world);
            Assert.IsTrue(world.SweepStrikes(line, Home + new Vec2(0, -4)), "where it lies as the boss winds up");
            Run(world, 1.05f);
            float now = Line(world).Direction.Angle;
            Assert.IsTrue(world.SweepStrikes(line, boss.Position + Vec2.FromAngle(now + 20 * MathF.PI / 180) * 5), "ahead of it");
            Assert.IsFalse(world.SweepStrikes(line, boss.Position + Vec2.FromAngle(now - 20 * MathF.PI / 180) * 5), "behind it");
        }

        [Test]
        public void TheSheetSaysWhatASweepNeeds()
        {
            void Refused(string row) => Assert.IsTrue(Sheet("", row, Idle).Errors.Any(e => e.Contains("바늘")), row);
            Refused(Hands(speed: "0"));
            Refused(Hands(speed: "200"));
            Refused(Hands(count: "7"));
            Refused(Hands(spread: ""));
            Assert.IsTrue(Sheet("", Hands(speed: "-30"), Idle).Success);
            Assert.AreEqual(HitKind.Combo, DamageBands.KindOf(Dummy("", Hands(), Idle).Attacks[0]));
        }
    }
}
