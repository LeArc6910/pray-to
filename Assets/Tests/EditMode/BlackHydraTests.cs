using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // The black hydra (EB9, Docs/BlackHydra.md, World.BlackHydra.cs): three heads from the first, each with a third of its
    // health, that have to fall within one time or grow back one for one. A head that is gone lays none of its marks.
    // That each attack can be lived through is BossBeatsTests'.
    public class BlackHydraTests
    {
        const string Id = "black_hydra";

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
            world.AddLairGates(new[] { new DungeonGate(world.Gates.Count, 40, 20, Biome.Lake, lair: Bosses.Staged.Find(Id)) });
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

        static World.HydraBody Body(Boss boss) => (World.HydraBody)boss.Device;

        static List<BossProp> Limbs(World world, Boss boss) => world.Props.Where(p => p.Owner == boss.Id && p.Kind == PropKind.Limb).OrderBy(p => p.Order).ToList();

        // Blows at that head (a ranged one: a sword does not reach it up on its neck) until that much of it is gone.
        static void Cut(World world, Boss boss, Player by, World.HydraHead head, float share = 1)
        {
            float before = Body(boss).LeftOf(head);
            // A whole head until it falls: a sliver of it left is not a fallen head.
            for (int i = 0; i < 400 && (share >= 1 ? !Body(boss).Gone(head) : before - Body(boss).LeftOf(head) < share - 1e-3f) && !boss.IsDead; i++)
            {
                // Rearing up for a new phase it takes nothing.
                while (boss.State == BossState.Roar) Run(world, 0.1f);
                boss.Meet(Limbs(world, boss)[(int)head].Position, Vec2.Zero);
                world.Hurt(boss, by, 6000);
            }
            Assert.LessOrEqual(Body(boss).LeftOf(head), Math.Max(0, before - share) + 1e-3f, $"{head}");
        }

        static readonly World.HydraHead[] All = { World.HydraHead.Fierce, World.HydraHead.Sly, World.HydraHead.Drowsy };

        // What was on the ground before it, whose beats are told by the same numbers.
        static HashSet<int> Force(World world, Boss boss, string id, int phase)
        {
            boss.Position = boss.LastPosition = boss.Home;
            Run(world, World.TickSeconds);
            boss.Phase = phase;
            var old = new HashSet<int>(world.Hazards.Select(h => h.Id));
            Assert.IsTrue(world.ForceAttack(boss, id), id);
            return old;
        }

        [Test]
        public void ItHasThreeHeadsFromTheFirstAndNeverMore()
        {
            var world = Lair(out var boss, out var player);
            Assert.AreEqual(World.HydraHeads + 2, Limbs(world, boss).Count, "three heads, and what tells which way it lies");
            foreach (var head in All) Assert.AreEqual(1, Body(boss).LeftOf(head), 0.001f);
            Cut(world, boss, player, World.HydraHead.Sly);
            Run(world, World.HydraWindowAlone + 1);
            Assert.AreEqual(World.HydraHeads + 2, Limbs(world, boss).Count, "one for one");
        }

        [Test]
        public void TheThreeWithinOneTimeAndItIsDead()
        {
            var world = Lair(out var boss, out var player);
            foreach (var head in All)
            {
                Assert.IsFalse(boss.IsDead);
                Cut(world, boss, player, head);
                Run(world, 0.2f);
            }
            Assert.IsTrue(boss.IsDead);
        }

        [Test]
        public void OneTooLateAndThoseThatFellGrowBack([Values(1, 2)] int players)
        {
            var world = Lair(out var boss, out var player, players);
            Cut(world, boss, player, World.HydraHead.Fierce);
            Assert.IsTrue(Body(boss).Gone(World.HydraHead.Fierce));
            float window = players > 1 ? World.HydraWindow : World.HydraWindowAlone;
            Assert.AreEqual(window, Body(boss).WindowSeconds, 0.1f);
            Run(world, window / 2);
            // Another falls: the time does not start anew.
            Cut(world, boss, player, World.HydraHead.Sly);
            Assert.LessOrEqual(Body(boss).WindowSeconds, window / 2 + 0.1f);
            float rest = Body(boss).WindowSeconds;
            Run(world, rest + 3);
            Assert.IsFalse(boss.IsDead);
            Assert.AreEqual(World.HydraGrown, Body(boss).LeftOf(World.HydraHead.Fierce), 0.01f);
            Assert.AreEqual(World.HydraGrown, Body(boss).LeftOf(World.HydraHead.Sly), 0.01f);
            Assert.AreEqual(0, Body(boss).WindowSeconds, 0.001f);
            float left = All.Sum(h => Body(boss).LeftOf(h)) / World.HydraHeads;
            Assert.AreEqual(left, boss.Health / (float)boss.MaxHealth, 0.01f, "its health is that of its heads");
        }

        // Awakened, its heads have many times as much (Docs/BossHealthPlan.md), and the time grows by the root of it.
        [Test]
        public void AwakenedTheTimeToCutTheOthersIsLonger([Values(1, 2)] int players)
        {
            float last = 0;
            foreach (int awakening in new[] { 0, 1, 5, 10 })
            {
                var world = Lair(out var boss, out var player, players, awakening: awakening);
                Body(boss).Force((int)World.HydraHead.Fierce);
                var step = boss.Definition.AwakenStep(awakening);
                float window = (players > 1 ? World.HydraWindow : World.HydraWindowAlone) * MathF.Sqrt(step.Health / step.Device);
                Assert.AreEqual(window, Body(boss).WindowSeconds, 0.1f, $"awakening {awakening}");
                Assert.Greater(window, last);
                last = window;
            }
        }

        [Test]
        public void GrowingBackItDoesNotGoBackAPhase()
        {
            var world = Lair(out var boss, out var player);
            Cut(world, boss, player, World.HydraHead.Drowsy);
            Cut(world, boss, player, World.HydraHead.Sly, 0.9f);
            Run(world, 0.2f);
            int phase = boss.Phase;
            Assert.GreaterOrEqual(phase, 2);
            Run(world, World.HydraWindowAlone + 4);
            Assert.AreEqual(phase, boss.Phase);
        }

        [Test]
        public void AHeadThatIsGoneBitesNoMore()
        {
            foreach (var head in All)
            {
                var world = Lair(out var boss, out var player);
                Cut(world, boss, player, head);
                Run(world, 2.5f);
                var old = Force(world, boss, World.HydraBite, 1);
                var seen = new HashSet<string>();
                Run(world, 4, () =>
                {
                    foreach (var hazard in world.Hazards.Where(h => h.Source == boss.Id && !old.Contains(h.Id)))
                        if (boss.Attack?.Id == World.HydraBite && boss.Attack.BeatAt(hazard.Beat) is BossBeat beat) seen.Add(beat.Id);
                });
                string gone = head == World.HydraHead.Fierce ? "fierce" : head == World.HydraHead.Sly ? "sly" : "drowsy";
                Assert.IsFalse(seen.Contains(gone), $"{gone} after it fell");
                Assert.AreEqual(2, seen.Count(s => s == "fierce" || s == "sly" || s == "drowsy"), string.Join(",", seen));
            }
        }

        [Test]
        public void EachHeadStrikesByItsTemper()
        {
            var world = Lair(out var boss, out var player);
            player.Position = boss.Home + new Vec2(-4, -6);
            Run(world, 2);
            var old = Force(world, boss, World.HydraBite, 1);
            var at = new Dictionary<string, Vec2>();
            var stood = new Dictionary<string, Vec2>();
            Run(world, 2.4f, () =>
            {
                // Walking steadily to the right.
                player.Position += new Vec2(3 * World.TickSeconds, 0);
                foreach (var hazard in world.Hazards.Where(h => h.Source == boss.Id && !old.Contains(h.Id)))
                    if (boss.Attack?.Id == World.HydraBite && boss.Attack.BeatAt(hazard.Beat) is BossBeat beat && !at.ContainsKey(beat.Id)) (at[beat.Id], stood[beat.Id]) = (hazard.Position, player.Position);
            });
            Assert.AreEqual(0, at["fierce"].X - stood["fierce"].X, 0.6f, "where one stands");
            Assert.Less(at["drowsy"].X, stood["drowsy"].X - 2, "where one was");
        }

        [Test]
        public void WhereItCameDownAHeadIsWithinASwordsReach()
        {
            var world = Lair(out var boss, out var player);
            player.Position = boss.Home + new Vec2(0, -6);
            Run(world, 2);
            Force(world, boss, World.HydraBite, 1);
            Run(world, 0.5f);
            Assert.IsFalse(Body(boss).IsLow(World.HydraHead.Fierce), "up on its neck until it strikes");
            bool low = false;
            Run(world, 2.5f, () => low |= Body(boss).IsLow(World.HydraHead.Fierce));
            Assert.IsTrue(low);
        }

        // Its marks as they come up, once each, with the beat that laid them.
        static void Watch(World world, Boss boss, string id, int phase, float seconds, Action<Hazard, BossBeat> laid, Action each = null)
        {
            var seen = Force(world, boss, id, phase);
            Run(world, seconds, () =>
            {
                each?.Invoke();
                foreach (var hazard in world.Hazards.Where(h => h.Source == boss.Id && !h.Safe).ToList())
                    if (boss.Attack?.Id == id && boss.Attack.BeatAt(hazard.Beat) is BossBeat beat && seen.Add(hazard.Id)) laid(hazard, beat);
            });
        }

        [Test]
        public void EachNeckOfThePillarBecomesTwoAndOneComesAtWhoeverFled([Values(2, 3)] int phase)
        {
            var world = Lair(out var boss, out var player);
            var grown = new Dictionary<string, List<Vec2>>();
            bool reached = true;
            Watch(world, boss, World.BlackPillar, phase, 12.6f, (hazard, beat) =>
            {
                if (!grown.TryGetValue(beat.Id, out var many)) grown[beat.Id] = many = new List<Vec2>();
                many.Add(hazard.Position);
                if (beat.Id == "twin" && many.Count == 2) reached = many.Any(at => Vec2.Distance(at, player.Position) < 1f);
            }, () => { if (!grown.ContainsKey("four")) player.Position += new Vec2(0.15f, 0); });
            Assert.AreEqual(1, grown["stem"].Count);
            Assert.AreEqual(2, grown["twin"].Count);
            Assert.AreEqual(4, grown["four"].Count);
            Assert.AreEqual(phase == 3, grown.ContainsKey("eight"), "it grows once more in the last phase");
            if (phase == 3) Assert.AreEqual(8, grown["eight"].Count);
            Assert.AreEqual(6, grown["split"].Count, "two for each of the three heads");
            Assert.IsTrue(reached, "one of the two comes at whoever fled the first");
        }

        [Test]
        public void ThePillarPoursOnAllButTheNewestStumpsAndThenOnAllButTheFirst([Values(2, 3)] int phase)
        {
            var world = Lair(out var boss, out var player);
            Vec2 root = Vec2.Zero;
            var newest = new List<Vec2>();
            int pours = 0;
            Watch(world, boss, World.BlackPillar, phase, 12.6f, (hazard, beat) =>
            {
                if (beat.Id == "stem") root = hazard.Position;
                if (beat.Id == (phase == 3 ? "eight" : "four")) newest.Add(hazard.Position);
                if (beat.Id != "pour" && beat.Id != "fall") return;
                pours++;
                var dry = world.Hazards.Where(h => h.Safe && h.ResolveTick == hazard.ResolveTick).Select(h => h.Position).ToList();
                CollectionAssert.AreEquivalent(beat.Id == "fall" ? new List<Vec2> { root } : newest, dry);
                foreach (var at in dry) Assert.IsTrue(boss.Device.Spares(hazard, at));
                if (beat.Id == "fall" || dry.All(at => Vec2.Distance(at, root) > World.StumpDry)) Assert.AreEqual(beat.Id == "fall", boss.Device.Spares(hazard, root), "the first stump is dry only at the last");
            }, () => { if (newest.Count == 0) player.Position += new Vec2(0.15f, 0); });
            Assert.AreEqual(2, pours);
        }

        // The drop that comes after whoever stands on the last dry stump is stepped out of without leaving it, wherever on it
        // they stand (Docs/EffectReview/black_hydra.md).
        [Test]
        public void TheDropAfterTheLastDryStumpLeavesRoomOnIt([Values(2, 3)] int phase, [Values(0f, 1.2f, 2.3f)] float off)
        {
            var world = Lair(out var boss, out var player);
            Vec2 root = Vec2.Zero;
            Hazard fall = null, drip = null;
            Watch(world, boss, World.BlackPillar, phase, 12.6f, (hazard, beat) =>
            {
                if (beat.Id == "stem") root = hazard.Position;
                if (beat.Id == "fall") fall = hazard;
                if (beat.Id != "drip") return;
                drip = hazard;
                float room = 0;
                for (int i = 0; i < 48; i++)
                    for (float far = 0; far <= World.StumpDry - 0.2f; far += 0.1f)
                    {
                        var at = root + Vec2.FromAngle(i * MathF.PI / 24) * far;
                        if (!world.StrikesAt(drip, at) && boss.Device.Spares(fall, at)) room = MathF.Max(room, World.StumpDry - Vec2.Distance(at, root) + Vec2.Distance(at, drip.Position) - drip.Size);
                    }
                Assert.Greater(room, 0.4f, "a step's width of dry ground is left");
            }, () => { if (fall != null) player.Position = root + new Vec2(off, 0); });
            Assert.IsNotNull(drip);
            Assert.Less(Vec2.Distance(drip.Position, player.Position), 0.3f, "at whoever stands there");
        }

        [Test]
        public void TheTideIsKeptOffOnlyBehindANeckOnTheSideTheWaterDoesNotComeFrom()
        {
            var world = Lair(out var boss, out var player);
            var necks = new List<int>();
            Watch(world, boss, World.MotherTide, 3, 12.6f, (hazard, beat) =>
            {
                if (hazard.Shape != HazardShape.Circle || Vec2.Distance(hazard.Position, boss.Home) > 0.1f || hazard.Size < 15) return;
                var behind = world.Hazards.Where(h => h.Safe && h.ResolveTick == hazard.ResolveTick).ToList();
                necks.Add(behind.Count);
                foreach (var lee in behind)
                {
                    Assert.IsTrue(boss.Device.Spares(hazard, boss.Home + lee.Direction * 6));
                    Assert.IsFalse(boss.Device.Spares(hazard, boss.Home + lee.Direction * (World.LeeFar + 0.5f)), "a neck reaches no farther");
                    var over = Vec2.FromAngle(lee.Direction.Angle + lee.Width * MathF.PI / 180);
                    var back = Vec2.FromAngle(lee.Direction.Angle - lee.Width * MathF.PI / 180);
                    Assert.IsFalse(boss.Device.Spares(hazard, boss.Home + over * 6) || boss.Device.Spares(hazard, boss.Home + back * 6), "nor to its other side");
                }
            });
            CollectionAssert.AreEqual(new[] { 3, 3, 6, 6, 1 }, necks, "three, dragged; six, and round the other way; one");
        }

        [Test]
        public void AHeadThatIsGoneHasNoNeckToLieAcrossTheLake()
        {
            var world = Lair(out var boss, out var player);
            Cut(world, boss, player, World.HydraHead.Fierce);
            Cut(world, boss, player, World.HydraHead.Drowsy);
            Run(world, 0.1f);
            int most = 0;
            Watch(world, boss, World.MotherTide, 3, 5, (hazard, beat) => { if (beat.Id == "neck") most++; });
            Assert.AreEqual(1, most);
        }

        // Someone who sees what lies on the ground a quarter of a second after it came up, rolls no more often than one can,
        // and knows one thing of each: not to be driven far from the first stump, and to stay close to the body in the tide.
        [Test]
        public void WhoeverReadsAFinisherGetsThroughIt([Values(World.BlackPillar, World.MotherTide)] string id, [Values(2, 3)] int phase, [Values(0, 1, 2, 3, 4, 5)] int from)
        {
            if (id == World.MotherTide && phase == 2) return;
            var world = Lair(out var boss, out var player, seed: (ulong)(20 + from));
            player.Position = boss.Home + Vec2.FromAngle(from * 1.1f) * (4 + from);
            Run(world, 0.1f);
            var reader = new Reader(world, boss, player, id == World.BlackPillar ? player.Position : boss.Home);
            var old = Force(world, boss, id, phase);
            Run(world, 12.6f, () => reader.Step(h => !old.Contains(h.Id)));
            TestContext.WriteLine($"{id} {phase} {from}: rolls {reader.Rolls}, walked {reader.Walked:0}");
            Assert.IsEmpty(reader.Hits, string.Join(", ", reader.Hits));
        }

        // Plans its way over a grid each time something new comes up: a cell is what one walks in a tenth of a second.
        sealed class Reader
        {
            const float Cell = 0.45f, Tenth = 0.1f, Close = 5;
            const int Side = 61, Rest = 9, RollSteps = 3, RollCost = 9;
            static readonly (int X, int Y)[] Ways = { (0, 0), (1, 0), (-1, 0), (0, 1), (0, -1) };
            static readonly (int X, int Y)[] Rolled = { (7, 0), (-7, 0), (0, 7), (0, -7), (5, 5), (5, -5), (-5, 5), (-5, -5) };
            readonly World _world;
            readonly Boss _boss;
            readonly Player _player;
            readonly Vec2 _near;
            readonly HashSet<int> _known = new HashSet<int>();
            // Where one is at each tenth to come, and whether a roll carries one there.
            readonly List<(Vec2 At, bool Safe)> _way = new List<(Vec2, bool)>();
            int _tick, _rest;
            public readonly List<string> Hits = new List<string>();
            public int Rolls;
            public float Walked;

            public Reader(World world, Boss boss, Player player, Vec2 near) => (_world, _boss, _player, _near) = (world, boss, player, near);

            public void Step(Func<Hazard, bool> its)
            {
                var marks = _world.Hazards.Where(h => h.Source == _boss.Id && h.Damage > 0 && !h.Safe && its(h)).ToList();
                bool safe = _way.Count > 0 && _way[0].Safe;
                foreach (var h in marks)
                    if (h.ResolveTick == _world.Tick + 1 && !safe && _world.StrikesAt(h, _player.Position)) Hits.Add($"{_boss.Attack?.BeatAt(h.Beat)?.Id} {_tick * World.TickSeconds:0.0}");
                _tick++;
                if (_rest > 0) _rest--;
                var seen = marks.Where(h => _world.Tick - h.StartTick >= World.Ticks(0.25f)).ToList();
                // Never out of the middle of a roll.
                if (!safe && _tick % World.Ticks(Tenth) == 0 && seen.Any(h => !_known.Contains(h.Id)))
                {
                    foreach (var h in seen) _known.Add(h.Id);
                    Plan(seen);
                }
                if (_way.Count == 0) return;
                var to = _way[0].At - _player.Position;
                int left = World.Ticks(Tenth) - _tick % World.Ticks(Tenth);
                if (left == World.Ticks(Tenth) && _way[0].Safe && _rest == 0) { Rolls++; _rest = World.Ticks(Rest * Tenth); }
                Walked += to.Length / left;
                _player.Position += to / left;
                if (left == 1) _way.RemoveAt(0);
            }

            // The shortest way under none of them as they land, and out from under them as soon as can be.
            void Plan(List<Hazard> marks)
            {
                _way.Clear();
                var start = _player.Position;
                int per = World.Ticks(Tenth), last = (int)(marks.Max(h => h.ResolveTick) - _world.Tick) / per + 2, all = Side * Side, middle = Side / 2;
                Vec2 At(int i) => start + new Vec2(i % Side - middle, i / Side - middle) * Cell;
                var open = Enumerable.Range(0, all).Select(i => Vec2.Distance(At(i), _boss.Home) < _boss.Arena.Span - 0.8f && (_boss.Attack?.Id != World.MotherTide || Vec2.Distance(At(i), _boss.Home) > 4)).ToArray();
                // One does not wait under any of them.
                var under = Enumerable.Range(0, all).Select(i => open[i] && marks.Any(h => _world.StrikesAt(h, At(i))) ? 0.8f : 0).ToArray();
                // By the tenth, by how long until one can roll again, by the cell.
                var cost = new float[last + RollSteps + 1][][];
                var came = new int[cost.Length][][];
                for (int t = 0; t < cost.Length; t++)
                {
                    cost[t] = Enumerable.Range(0, Rest + 1).Select(_ => Enumerable.Repeat(float.MaxValue, all).ToArray()).ToArray();
                    came[t] = Enumerable.Range(0, Rest + 1).Select(_ => new int[all]).ToArray();
                }
                cost[0][Math.Min(Rest, (_rest + per - 1) / per)][middle * Side + middle] = 0;
                int reached = 0;
                for (int t = 0; t <= last; t++)
                {
                    if (t > 0)
                    {
                        // Between two of them it counts for both.
                        long then = _world.Tick + t * per;
                        foreach (var h in marks.Where(h => h.ResolveTick > then - per && h.ResolveTick <= then + per))
                            for (int i = 0; i < all; i++)
                                if (cost[t].Any(c => c[i] < float.MaxValue) && _world.StrikesAt(h, At(i))) foreach (var c in cost[t]) c[i] = float.MaxValue;
                    }
                    if (cost[t].All(c => c.All(v => v == float.MaxValue))) break;
                    reached = t;
                    if (t == last) break;
                    for (int rest = 0; rest <= Rest; rest++)
                        for (int i = 0; i < all; i++)
                        {
                            float now = cost[t][rest][i];
                            if (now == float.MaxValue) continue;
                            foreach (var (x, y) in Ways) Go(t, 1, rest, Math.Max(0, rest - 1), i, x, y, now + under[i] + (x == 0 && y == 0 ? 0 : 1));
                            if (rest == 0) foreach (var (x, y) in Rolled) Go(t, RollSteps, rest, Rest - RollSteps, i, x, y, now + RollCost + under[i] * RollSteps);
                        }
                }
                void Go(int t, int steps, int rest, int then, int i, int x, int y, float c)
                {
                    int nx = i % Side + x, ny = i / Side + y;
                    if (nx < 0 || ny < 0 || nx >= Side || ny >= Side || !open[ny * Side + nx] || c >= cost[t + steps][then][ny * Side + nx]) return;
                    cost[t + steps][then][ny * Side + nx] = c;
                    came[t + steps][then][ny * Side + nx] = i + all * (rest + (Rest + 1) * steps);
                }
                (int Left, int Cell) at = (0, 0);
                float best = float.MaxValue;
                for (int rest = 0; rest <= Rest; rest++)
                    for (int i = 0; i < all; i++)
                    {
                        float ends = cost[reached][rest][i] == float.MaxValue ? float.MaxValue : cost[reached][rest][i] + Math.Max(0, Vec2.Distance(At(i), _near) - Close) * 1.5f;
                        if (ends < best) (best, at) = (ends, (rest, i));
                    }
                for (int t = reached; t > 0;)
                {
                    int from = came[t][at.Left][at.Cell], cell = from % all, rest = from / all % (Rest + 1), steps = from / all / (Rest + 1);
                    for (int k = steps; k > 0; k--) _way.Insert(0, (At(cell) + (At(at.Cell) - At(cell)) * (k / (float)steps), steps > 1));
                    (t, at) = (t - steps, (rest, cell));
                }
            }
        }

        [Test]
        public void UnderTheWaterOnlyItsHeadsAreMetAndNoOneIsPushed()
        {
            var world = Lair(out var boss, out var player);
            Force(world, boss, World.HydraDive, 2);
            bool sunk = false;
            Run(world, 3, () =>
            {
                if (!Body(boss).Sunk) return;
                sunk = true;
                Assert.AreEqual(World.HydraHeads, boss.Device.Bodies.Count);
            });
            Assert.IsTrue(sunk);
            // It may go under once more by itself after it.
            bool up = false;
            Run(world, 4, () => up |= !Body(boss).Sunk);
            Assert.IsTrue(up, "and up again");
        }

        // Its rain begins with a step back into the lake, in the first phase alone, and nothing else does.
        [TestCase("black_rain", 1, true)]
        [TestCase("hydra_bite", 1, false)]
        [TestCase("black_rain", 2, false)]
        [TestCase("hydra_jets", 1, false)]
        public void ItDrawsBackFromThoseBeforeItInItsFirstPhase(string attack, int phase, bool draws)
        {
            var world = Lair(out var boss, out var player);
            player.Position = boss.Home + new Vec2(0, -6);
            Force(world, boss, attack, phase);
            var from = boss.Position;
            float before = Vec2.Distance(from, player.Position), fastest = 0;
            var was = from;
            Run(world, 1.2f, () => { fastest = Math.Max(fastest, Vec2.Distance(was, boss.Position)); was = boss.Position; });
            float after = Vec2.Distance(boss.Position, player.Position);
            if (draws) Assert.Greater(after, before + 2, "further off");
            else Assert.Less(Math.Abs(after - before), 1, "where it was");
            Assert.IsTrue(boss.Arena.Holds(boss.Position, -4.5f), "still in its lake");
            Assert.Less(fastest, 1, "drawn, not thrown");
        }
    }
}
