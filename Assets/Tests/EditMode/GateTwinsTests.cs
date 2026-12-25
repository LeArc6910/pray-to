using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // The two gatekeepers of the black castle (EB1, Docs/Bosses.md 쌍둥이 보스): one fight with two bodies. Placed, woken,
    // reset and felled together; one that goes down alone rises again; and neither its finishers nor a harder world take
    // a full bar in one blow.
    public class GateTwinsTests
    {
        static readonly Vec2 Home = TileMap.Center(20, 22);

        static World Arena(out Boss frost, out Boss ember, out Player player, int players = 1, bool story = false)
        {
            var world = new World(Maps.Room(44), TileMap.Center(20, 5), Monsters.Shipped, 7, new WorldConfig { EnemyTarget = 0 });
            frost = world.PlaceBoss(Bosses.Shipped.Find("gate_twins"), Home, 12);
            ember = frost.Twin;
            player = world.AddPlayer("a", null);
            player.Position = Home + new Vec2(0, -5);
            for (int i = 1; i < players; i++) world.AddPlayer("p" + i, null).Position = Home + new Vec2(i, -5);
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

        static World Awake(out Boss frost, out Boss ember, out Player player, int players = 1)
        {
            var world = Arena(out frost, out ember, out player, players);
            Run(world, 0.2f);
            return world;
        }

        // Struck down to nothing, whatever it was about.
        static void Fell(World world, Boss boss)
        {
            for (int i = 0; i < 200 && boss.Invulnerable; i++) Run(world, World.TickSeconds);
            Assert.IsFalse(boss.Invulnerable, "it can be struck");
            world.Hurt(boss, (int)boss.MaxHealth * 3);
        }

        [Test]
        public void TheBestiaryHoldsOnePageForThePair()
        {
            var pages = Records.Entries(RecordGroup.Bosses, null, Bosses.Shipped.Bosses, null, null).Select(e => e.Id).ToList();
            Assert.That(pages, Does.Contain("gate_twins"));
            Assert.That(pages, Does.Not.Contain("gate_twins_ember"));
        }

        [Test]
        public void TheTwoStandWakeAndGoBackTogether()
        {
            var world = Arena(out var frost, out var ember, out var player);
            Assert.AreEqual(2, world.Bosses.Count);
            Assert.AreSame(frost, ember.Twin);
            Assert.IsTrue(ember.IsSecond);
            Assert.AreEqual("gate_twins_ember", ember.Definition.Id);
            Assert.AreEqual(BossState.Dormant, frost.State);
            Assert.AreEqual(BossState.Dormant, ember.State);
            Assert.AreEqual(World.GateStand * 2, Vec2.Distance(frost.Position, ember.Position), 1e-3f, "side by side before their gate");
            Assert.IsFalse(Bosses.Shipped.Fights.Any(b => b.IsSecond), "the second is no fight of its own");
            Run(world, 0.2f);
            Assert.AreNotEqual(BossState.Dormant, frost.State);
            Assert.AreNotEqual(BossState.Dormant, ember.State);
            world.Hurt(ember, 5000);
            player.Position = TileMap.Center(20, 3);
            Run(world, 12);
            Assert.AreEqual(BossState.Dormant, frost.State);
            Assert.AreEqual(BossState.Dormant, ember.State, "left alone both lie back down");
            Assert.AreEqual(ember.MaxHealth, ember.Health);
        }

        [Test]
        public void OneDownAloneLiesUntouchableAndRisesWithPartOfItsHealth()
        {
            foreach (int players in new[] { 1, 2 })
            {
                var world = Awake(out var frost, out var ember, out _, players);
                Fell(world, ember);
                Assert.AreEqual(BossState.Down, ember.State);
                Assert.IsTrue(ember.Invulnerable);
                float before = ember.Health;
                world.Hurt(ember, 9999);
                Assert.AreEqual(before, ember.Health);
                float whole = players > 1 ? World.TwinDownSeconds : World.TwinDownSecondsAlone;
                var events = Run(world, whole - 0.5f);
                Assert.AreEqual(BossState.Down, ember.State, $"{players} players: {whole} seconds");
                Assert.IsFalse(events.Any(e => e.Type == SimEventType.BossDefeated));
                events = Run(world, 0.7f);
                Assert.AreNotEqual(BossState.Down, ember.State);
                Assert.AreEqual(ember.MaxHealth * World.RiseShare, ember.Health, 1);
                Assert.IsTrue(events.Any(e => e.Type == SimEventType.Cue && e.Amount == World.CueRise && e.Source == ember.Id));
            }
        }

        [Test]
        public void BothDownWithinTheTimeEndsTheFightOnce([Values(false, true)] bool secondLast)
        {
            var world = Awake(out var frost, out var ember, out _);
            var first = secondLast ? frost : ember;
            var last = secondLast ? ember : frost;
            Fell(world, first);
            Run(world, 1);
            Fell(world, last);
            var events = world.TakeEvents().Concat(Run(world, 1)).ToList();
            Assert.AreEqual(1, events.Count(e => e.Type == SimEventType.BossDefeated), "one fight won");
            Assert.AreEqual(frost.Id, events.Single(e => e.Type == SimEventType.BossDefeated).Source);
            Assert.AreEqual(2, events.Count(e => e.Type == SimEventType.Died && (e.Source == frost.Id || e.Source == ember.Id)));
            Assert.IsEmpty(world.Bosses);
        }

        [Test]
        public void TheirPhaseGoesByTheHealthOfBothAndNeverBack()
        {
            var world = Awake(out var frost, out var ember, out _);
            world.Hurt(frost, (int)(frost.MaxHealth * 0.5f)); // 75% of the two
            Run(world, 0.1f);
            Assert.AreEqual(1, frost.Phase);
            world.Hurt(ember, (int)(ember.MaxHealth * 0.2f)); // 65%
            Run(world, 0.1f);
            Assert.AreEqual(2, frost.Phase);
            Assert.AreEqual(2, ember.Phase);
            Assert.AreEqual(BossState.Roar, frost.State);
            Assert.AreEqual(BossState.Roar, ember.State, "they roar as one");
            Fell(world, frost); // 40%: the third
            Run(world, 0.1f);
            Assert.AreEqual(3, ember.Phase);
            Run(world, World.TwinDownSecondsAlone + 2);
            Assert.AreEqual(3, frost.Phase, "one that rises brings no phase back");
            Assert.AreEqual(3, ember.Phase);
        }

        [Test]
        public void WhatTheyLayTogetherBothLayAndOneAloneDoesNot([Values("bound_cord", "mirror_step", "ice_and_ash", "door_vow")] string id)
        {
            var world = Awake(out var frost, out var ember, out _);
            Assert.IsTrue(world.ForceAttack(ember, id), "asked of either, the first begins it");
            Assert.AreEqual(id, frost.Attack.Id);
            Assert.AreEqual(id, ember.Attack.Id);
            Assert.AreEqual(BossState.Telegraph, frost.State);
            Assert.AreEqual(BossState.Telegraph, ember.State);
            Assert.IsTrue(world.Hazards.Any(h => h.Source == frost.Id), "marked before it strikes");
            var stood = (frost.Position, ember.Position);
            Run(world, frost.Attack.Telegraph + 0.1f);
            if (id == "mirror_step")
            {
                Assert.Less(Vec2.Distance(stood.Item1, ember.Position), 1.5f, "they have changed places");
                Assert.Less(Vec2.Distance(stood.Item2, frost.Position), 1.5f);
            }
            if (id == "bound_cord")
            {
                Assert.IsTrue(world.Hazards.Any(h => h.Shape == HazardShape.Cord), "a cord is left between them");
                Fell(world, ember);
                Assert.IsFalse(world.Hazards.Any(h => h.Shape == HazardShape.Cord), "and goes with either of them");
            }
            else Fell(world, ember);
            Assert.IsFalse(world.ForceAttack(frost, id), "one alone cannot");
        }

        [Test]
        public void EveryAttackIsMarkedAndTheFinishersAreOnePerPhase()
        {
            var frost = Bosses.Shipped.Find("gate_twins");
            var all = frost.Attacks.Concat(frost.Twin.Attacks).ToList();
            Assert.IsFalse(all.Any(a => a.Warning == AttackWarning.Hidden));
            CollectionAssert.AreEquivalent(new[] { "frost_mirror", "door_vow" }, all.Where(a => a.Warning == AttackWarning.Strong).Select(a => a.Id).Distinct());
            foreach (var attack in all)
            {
                var (owner, found) = frost.AttackOf(frost.CauseOf(attack));
                Assert.AreSame(attack, found, "a screen told the cause finds the row");
                Assert.AreSame(frost.Attacks.Contains(attack) ? frost : frost.Twin, owner);
            }
            Assert.IsNull(frost.AttackOf(all.Count + 1).Attack);
        }

        // And not only in the sheet (none is Hidden there, above): the marks lie on the floor by the middle of the wind-up, in the arena.
        [Test]
        public void EveryAttackLaysItsMarkWhileItWindsUp()
        {
            foreach (string body in new[] { "gate_twins", "gate_twins_ember" })
                foreach (var attack in Bosses.Shipped.Find(body).Attacks)
                {
                    var world = Awake(out var frost, out var ember, out _);
                    var boss = body == "gate_twins" ? frost : ember;
                    Run(world, 6);
                    Assert.IsTrue(world.ForceAttack(boss, attack.Id), attack.Id);
                    Run(world, attack.Telegraph * 0.5f);
                    Assert.AreEqual(BossState.Telegraph, boss.State, attack.Id);
                    // The spiral has no floor of its own: its shots are seen coming.
                    if (attack.Shape == AttackShape.Spiral) continue;
                    Assert.IsTrue(world.Hazards.Any(h => h.Source == frost.Id || h.Source == ember.Id), $"{body} {attack.Id}: marked");
                }
        }

        // ---- The colours (Docs/BossRework.md 4.2) ----

        // Struck where they stand, no wound done to speak of: a player who may be branded and is not felled.
        static List<SimEvent> Struck(World world, float seconds, Action each = null)
        {
            var events = new List<SimEvent>();
            world.TestGround = true;
            foreach (var player in world.Players) world.SetUndying(player.Id, true);
            for (int i = 0; i < World.Ticks(seconds); i++)
            {
                foreach (var player in world.Players)
                {
                    player.HolyShield = 0;
                    player.Health = player.Stats.MaxHealth;
                }
                each?.Invoke();
                world.Step();
                events.AddRange(world.TakeEvents());
            }
            return events;
        }

        // One laid under the players, as big as told, landing in a moment.
        static List<SimEvent> Blow(World world, Boss boss, Vec2 at, float size, int damage = 10)
        {
            world.LayFor(boss, at, size, damage);
            return Struck(world, 0.4f);
        }

        static World Quiet(out Boss frost, out Boss ember, out Player player, int players = 1)
        {
            var world = Awake(out frost, out ember, out player, players);
            // Neither begins anything by itself.
            frost.StateTicks = ember.StateTicks = 100000;
            frost.State = ember.State = BossState.Recover;
            frost.Score = ember.Score = null;
            Struck(world, World.TintSeconds);
            foreach (var each in world.Players) each.Afflictions.Unbrand();
            return world;
        }

        [Test]
        public void ABlowBrandsWithItsColourAndTheSameColourAgainBurstsOnThoseNear()
        {
            var world = Quiet(out var frost, out var ember, out var player, 3);
            Player near = world.Players[1], far = world.Players[2];
            near.Position = player.Position + new Vec2(2.4f, 0);
            far.Position = player.Position + new Vec2(-7, 0);
            Blow(world, frost, player.Position, 0.8f);
            Assert.AreEqual(BrandKind.Cold, player.Afflictions.Brand);
            Assert.AreEqual(BrandKind.None, near.Afflictions.Brand);
            // Off the ice it has left, which would take the fire off again.
            player.Position += new Vec2(0, 3);
            near.Position += new Vec2(0, 3);
            Blow(world, ember, player.Position, 0.8f);
            Assert.AreEqual(BrandKind.Fire, player.Afflictions.Brand, "the other colour only takes its place");
            var events = Blow(world, ember, player.Position, 0.8f);
            var burst = events.Single(e => e.Type == SimEventType.Cue && e.Amount == World.CueBrandBurst);
            Assert.AreEqual(player.Id, burst.Source);
            Assert.Greater(burst.Direction.X, 0, "told as fire");
            Assert.AreEqual(BrandKind.None, player.Afflictions.Brand, "it is spent");
            Assert.IsTrue(events.Any(e => e.Type == SimEventType.Hit && e.Target == near.Id), "who stood near was struck too");
            Assert.IsFalse(events.Any(e => e.Type == SimEventType.Hit && e.Target == far.Id));
        }

        [Test]
        public void TheOtherColoursGroundTakesABrandOffAndTheGroundCools()
        {
            var world = Quiet(out var frost, out var ember, out var player);
            var aside = player.Position + new Vec2(6, 0);
            Blow(world, frost, player.Position, 1.2f);
            Assert.AreEqual(BossFloor.Frost, frost.Floor.At(player.Position), "it leaves its colour");
            Assert.AreEqual(BrandKind.Cold, player.Afflictions.Brand, "and its own colour does not take it off");
            Blow(world, ember, aside, 1.2f);
            Assert.AreEqual(BossFloor.Embers, frost.Floor.At(aside));
            player.Position = aside;
            Struck(world, 0.1f);
            Assert.AreEqual(BrandKind.None, player.Afflictions.Brand);
            Struck(world, World.TintSeconds);
            Assert.AreEqual(0, frost.Floor.Spoilt, "it cools");
            Blow(world, frost, player.Position, 0.8f);
            player.Position += new Vec2(5, 0);
            Struck(world, World.BrandSeconds);
            Assert.AreEqual(BrandKind.None, player.Afflictions.Brand, "and a brand wears off by itself");
        }

        // ---- The storm the other's colour spares from (Docs/BossRework.md 7.6) ----

        static (Boss Body, string Attack)[] Storms(Boss frost, Boss ember) => new[] { (ember, "cinder_fall"), (frost, "ice_shard") };

        [Test]
        public void AStormTakesTheWholeHallButTheGroundTheOtherHasColoured()
        {
            var world = Quiet(out var frost, out var ember, out var player, 2);
            var away = world.Players[1];
            foreach (var (body, attack) in Storms(frost, ember))
            {
                byte spares = body == frost ? BossFloor.Embers : BossFloor.Frost;
                body.Phase = 2;
                Assert.IsTrue(world.ForceAttack(body, attack));
                int storms = 0;
                for (int tick = 0; tick < World.Ticks(5); tick++)
                {
                    var storm = world.Hazards.FirstOrDefault(h => h.SparedOn != BossFloor.Clean);
                    if (storm != null)
                    {
                        // One keeps to the ground of the other's colour and one keeps off it.
                        Assert.AreEqual(spares, storm.SparedOn, attack);
                        var around = Enumerable.Range(0, 19 * 19).Select(i => frost.Home + new Vec2(i % 19 - 9, i / 19 - 9)).ToList();
                        var safe = around.Where(at => world.TintSpares(storm, at)).ToList();
                        if (safe.Count > 0) player.Position = safe[0];
                        away.Position = around.First(at => !world.TintSpares(storm, at));
                    }
                    var events = Struck(world, World.TickSeconds);
                    if (storm == null || world.Hazards.Contains(storm)) continue;
                    storms++;
                    bool Hit(Player p) => events.Any(e => e.Type == SimEventType.Hit && e.Target == p.Id && e.Source == body.Id);
                    Assert.IsTrue(Hit(away), attack + " strikes who is off it");
                    Assert.IsFalse(Hit(player), attack + " spares who is on it");
                    Assert.AreNotEqual(spares == BossFloor.Frost ? BossFloor.Embers : BossFloor.Frost, frost.Floor.At(away.Position), "and leaves no colour of its own");
                }
                Assert.Greater(storms, 0, attack);
                body.State = BossState.Recover;
                body.StateTicks = 100000;
                Struck(world, World.TintSeconds);
            }
        }

        [Test]
        public void WithTheOtherDownThereIsNoStormAndItsOwnBlowsComeInstead()
        {
            var world = Quiet(out var frost, out var ember, out _);
            foreach (var (body, attack) in Storms(frost, ember))
            {
                // Falling while the storm is up takes the storm with it.
                body.Phase = 2;
                Assert.IsTrue(world.ForceAttack(body, attack));
                bool up = false;
                for (int i = 0; i < World.Ticks(3) && !up; i++)
                {
                    Struck(world, World.TickSeconds);
                    up = world.Hazards.Any(h => h.SparedOn != BossFloor.Clean);
                }
                Assert.IsTrue(up, attack);
                Fell(world, body.Twin);
                Struck(world, World.TickSeconds * 2);
                Assert.IsFalse(world.Hazards.Any(h => h.SparedOn != BossFloor.Clean), attack + " goes with the other");
                body.State = BossState.Recover;
                body.StateTicks = 100000;
                body.Score = null;
                Struck(world, 0.5f);
                Assert.IsTrue(world.ForceAttack(body, attack));
                var laid = new HashSet<string>();
                Struck(world, 3.5f, () =>
                {
                    Assert.IsFalse(world.Hazards.Any(h => h.SparedOn != BossFloor.Clean), attack);
                    foreach (var h in world.Hazards.Where(h => h.Source == body.Id && h.Beat > 0)) laid.Add(body.Definition.Attacks.Single(a => a.Id == attack).Beats[h.Beat - 1].Id);
                });
                Assert.IsTrue(laid.Any(id => id.StartsWith("lone", StringComparison.Ordinal)), attack + ": " + string.Join(",", laid));
                for (int i = 0; i < 40 && body.Twin.State == BossState.Down; i++) Struck(world, 1);
                body.Twin.State = body.State = BossState.Recover;
                body.Twin.StateTicks = body.StateTicks = 100000;
                body.Score = body.Twin.Score = null;
                Struck(world, 1);
            }
        }

        [Test]
        public void EachPhaseAddsOneFinisherAndTheSecondsStays()
        {
            var frost = Bosses.Shipped.Find("gate_twins");
            foreach (var (phase, ids) in new[] { (2, new[] { "frost_mirror" }), (3, new[] { "frost_mirror", World.DoorVow }) })
                CollectionAssert.AreEquivalent(ids, frost.Attacks.Where(a => a.Warning == AttackWarning.Strong && a.InPhase(phase)).Select(a => a.Id), $"{phase}");
            Assert.IsFalse(frost.Attacks.Any(a => a.Warning == AttackWarning.Strong && a.InPhase(1)));
        }

        // ---- The mirror between the two (World.BossTwin.Glass.cs, Docs/BossPersonality.md) ----

        [Test]
        public void TheyCutFaceToFaceAcrossWhoeverStandsBetween()
        {
            foreach (float off in new[] { 0f, -14f, 14f })
            {
                var world = Awake(out var frost, out var ember, out var player);
                Run(world, 1);
                player.Position = Home + new Vec2(off, -5);
                Assert.IsTrue(world.ForceAttack(frost, World.GlassCut));
                Run(world, frost.Attack.Telegraph - 0.1f);
                Assert.Less(frost.Position.X, ember.Position.X - 6, $"{off}: Frost on the left, Ember on the right");
                Assert.AreEqual(frost.Position.Y, ember.Position.Y, 0.1f);
                Assert.Greater(frost.Facing.X, 0.9f, "each looks at the other");
                Assert.Less(ember.Facing.X, -0.9f);
                if (off == 0) Assert.AreEqual(player.Position.X, (frost.Position.X + ember.Position.X) / 2, 0.3f, "with the one they are after between them");
            }
        }

        [Test]
        public void WhatOneLaysComesUpOnTheOthersSideInTheOthersColour([Values("ice_lance", "frost_rush", "ember_spiral", "ember_sweep")] string id)
        {
            var world = Awake(out var frost, out var ember, out _);
            var body = id.StartsWith("ember", StringComparison.Ordinal) ? ember : frost;
            var other = body.Twin;
            other.State = BossState.Recover;
            other.StateTicks = 100000;
            other.Score = null;
            Run(world, 3);
            var before = world.Hazards.ToList();
            Assert.IsTrue(world.ForceAttack(body, id));
            var own = new List<Hazard>();
            var twin = new List<Hazard>();
            Run(world, 3, () =>
            {
                foreach (var h in world.Hazards.Where(h => h.Beat > 0 && !before.Contains(h) && !own.Contains(h) && !twin.Contains(h)))
                    (h.Source == body.Id ? own : twin).Add(h);
            });
            Assert.IsNotEmpty(twin);
            foreach (var h in twin)
            {
                Assert.AreEqual(other.Id, h.Source);
                var there = new Vec2(frost.Home.X * 2 - h.Position.X, h.Position.Y);
                Assert.IsTrue(own.Any(o => o.Shape == h.Shape && Vec2.Distance(o.Position, there) < 0.05f && (h.Shape == HazardShape.Circle || Vec2.Distance(o.Direction, new Vec2(-h.Direction.X, h.Direction.Y)) < 0.05f)),
                    $"{id}: {h.Shape} at {h.Position} is the likeness of nothing");
            }
        }

        [Test]
        public void WithTheOtherDownTheMirrorIsEmpty()
        {
            var world = Awake(out var frost, out var ember, out _);
            Fell(world, ember);
            Run(world, 0.2f);
            Assert.IsTrue(world.ForceAttack(frost, "ice_lance"));
            Run(world, 2, () => Assert.IsFalse(world.Hazards.Any(h => h.Beat > 0 && h.Source == ember.Id)));
        }

        [Test]
        public void TheCordWindsThemInOneWayAndRunsOutTheOther()
        {
            var world = Awake(out var frost, out var ember, out _);
            Assert.IsTrue(world.ForceAttack(frost, "bound_cord"));
            Run(world, frost.Attack.Telegraph + 0.2f);
            float Apart() => Vec2.Distance(frost.Position, ember.Position);
            float Angle() => (ember.Position - frost.Position).Angle;
            float Turned(float from) => MathF.IEEERemainder(Angle() - from, 2 * MathF.PI);
            Assert.Greater(Apart(), 12, "the cord crosses the ground");
            var cord = world.Hazards.Single(h => h.Shape == HazardShape.Cord);
            float whole = (cord.ResolveTick - world.Tick) * World.TickSeconds;
            float from = Angle();
            Run(world, 0.5f);
            float first = Turned(from);
            Assert.Greater(MathF.Abs(first), 0.2f, "it turns with them");
            float least = Apart();
            Run(world, whole - 1.2f, () => least = MathF.Min(least, Apart()));
            Assert.Less(least, 11, "drawn in as it winds up");
            Assert.Greater(Apart(), least + 2, "and out again");
            from = Angle();
            Run(world, 0.4f);
            Assert.Less(Turned(from) * first, 0, "the other way round");
        }

        [Test]
        public void TheFinishersAreMadeBackToBackAndTurning([Values("frost_mirror", "door_vow")] string id)
        {
            var world = Awake(out var frost, out var ember, out _);
            Assert.IsTrue(world.ForceAttack(frost, id));
            Run(world, frost.Attack.Telegraph + 0.1f);
            void BackToBack()
            {
                Assert.Less(Vec2.Distance(frost.Position, frost.Home), 1.2f, "in the middle");
                Assert.Less(Vec2.Dot(frost.Facing, ember.Facing), -0.95f, "each looks away from the other");
                Assert.Less(Vec2.Dot(frost.Facing, (ember.Position - frost.Position).Normalized), -0.9f);
            }
            BackToBack();
            var from = frost.Facing;
            Run(world, 1, BackToBack);
            Assert.Less(Vec2.Dot(from, frost.Facing), 0.7f, "and they turn");
        }

        [Test]
        public void AColourGoesOutSoonerOnTheOthersHalf()
        {
            var world = Quiet(out var frost, out var ember, out var player);
            Vec2 left = Home + new Vec2(-6, -5), right = Home + new Vec2(6, -5);
            foreach (var body in new[] { frost, ember })
            {
                foreach (var at in new[] { left, right }) world.LayFor(body, at, 1.2f, 10);
                Struck(world, World.TintShort + 0.3f);
                Assert.AreEqual(body == frost ? BossFloor.Frost : BossFloor.Clean, frost.Floor.At(left));
                Assert.AreEqual(body == frost ? BossFloor.Clean : BossFloor.Embers, frost.Floor.At(right));
                Struck(world, World.TintSeconds);
            }
        }

        [Test]
        public void FrostGoesInShortSlidesAndEmberInLongStrides()
        {
            var world = Awake(out var frost, out var ember, out var player);
            world.TestGround = true;
            Run(world, 1.5f);
            foreach (var body in new[] { frost, ember })
            {
                var steps = new List<float>();
                int held = 0;
                // It comes on for as long as it is not near enough for what it means to do.
                body.Attack = body.Definition.Attacks.OrderBy(a => a.Range).First();
                Assert.Less(body.Attack.Range, 20);
                player.Position = Home + new Vec2(0, -16);
                body.Position = Home + new Vec2(body.IsSecond ? 3 : -3, 14);
                var last = body.Position;
                body.Score = null;
                body.State = BossState.Approach;
                body.StateTicks = 100000;
                body.TargetId = player.Id;
                body.Twin.State = BossState.Recover;
                body.Twin.StateTicks = 100000;
                Run(world, 2.4f, () =>
                {
                    float gone = Vec2.Distance(last, body.Position);
                    last = body.Position;
                    if (body.State != BossState.Approach) return;
                    steps.Add(gone);
                    if (gone < 1e-4f) held++;
                });
                Assert.Greater(steps.Count, 20);
                Assert.Greater(held, 5, "it stops between");
                Assert.Greater(steps.Count - held, 8, "and goes on");
            }
        }

        [Test]
        public void NoBlowOfTheirsTakesAFullBarHoweverHardTheWorld()
        {
            foreach (var difficulty in DifficultySheet.Current.Levels)
            {
                var rows = HitTable.Build(Gear.Data, Monsters.Shipped, Bosses.Shipped, difficulty.Damage).Where(r => r.Who.StartsWith("검은 성 문지기")).ToList();
                Assert.IsNotEmpty(rows);
                foreach (var row in rows) Assert.LessOrEqual(row.Geared, DamageBands.SparedShare + 0.001f, $"{difficulty.Name} {row.What}");
            }
            // The cap only takes back what the difficulty added: what kills on easy still does.
            Assert.AreEqual(95, DamageBands.Spared(117, 90, 100));
            Assert.AreEqual(130, DamageBands.Spared(160, 130, 100));
            Assert.AreEqual(40, DamageBands.Spared(40, 30, 100));
        }

        [Test]
        public void ARealBlowInAHardWorldLeavesADressedPlayerStanding()
        {
            var world = new World(Maps.Room(44), TileMap.Center(20, 5), Monsters.Shipped, 7, new WorldConfig { EnemyTarget = 0, Difficulty = WorldDifficulty.Hard }, Gear.Data);
            var frost = world.PlaceBoss(Bosses.Shipped.Find("gate_twins"), Home, 12);
            var player = world.AddPlayer("a", HitTable.Wearing(Gear.Data, 6));
            world.GainExperience(player, Leveling.TotalFor(52) - player.Experience);
            player.Health = player.Stats.MaxHealth;
            player.Position = Home + new Vec2(0, -5);
            world.Step();
            Assert.IsTrue(world.ForceAttack(frost, "frost_mirror"));
            player.Health = player.Stats.MaxHealth;
            float dealt = 0;
            for (int i = 0; i < World.Ticks(3) && dealt == 0; i++)
            {
                world.Step();
                dealt = world.TakeEvents().Where(e => e.Type == SimEventType.Hit && e.Target == player.Id && e.Source == frost.Id).Sum(e => e.Amount);
            }
            Assert.Greater(dealt, player.Stats.MaxHealth * 0.85f);
            Assert.LessOrEqual(dealt, player.Stats.MaxHealth * DamageBands.SparedShare);
            Assert.IsFalse(player.IsDead);
        }

        static Boss InLair(ulong seed, out World world, out DungeonLayout layout, out Player player)
        {
            var map = new TileMap(320, 40, TileType.Floor);
            for (int x = 0; x < map.Width; x++)
            {
                map[x, 0] = TileType.Wall;
                map[x, map.Height - 1] = TileType.Wall;
            }
            map.AddPocket(DungeonPocket.Rows);
            world = new World(map, new Vec2(10.5f, 10.5f), Monsters.Shipped, seed, new WorldConfig { EnemyTarget = 0 }, Gear.Data, Tiles.Shipped);
            world.AddLairGates(new[] { new DungeonGate(world.Gates.Count, 40, 20, Biome.Ice, lair: Bosses.Staged.Find("gate_twins")) });
            var gate = world.Gates.Last();
            player = world.AddPlayer("a", null);
            player.JourneyStep = 1000;
            player.Position = gate.Center;
            Assert.IsTrue(world.EnterDungeon(player.Id, gate.Index));
            layout = world.DungeonOf(gate).Layout;
            return world.Bosses.Single(b => !b.IsSecond);
        }

        [Test]
        public void TheirHallIsSplitByIceThatBreaksInTheSecondPhase()
        {
            for (ulong seed = 1; seed <= 6; seed++)
            {
                var frost = InLair(seed, out var world, out var layout, out var player);
                var ember = frost.Twin;
                Assert.AreEqual(ArenaForm.Split, frost.Arena.Form);
                Assert.IsTrue(world.Map.InPocket(frost.Position));
                Assert.IsNotEmpty(layout.Shifts);
                Assert.IsTrue(layout.Shifts.All(s => world.Map[s.X, s.Y] == TileType.IceColumn));
                Run(world, World.EnterSeconds + 0.2f);
                Assert.AreEqual(BossState.Dormant, frost.State, "asleep until someone walks up");
                player.Position = frost.Home + new Vec2(3, 2);
                Run(world, 8);
                Assert.AreNotEqual(BossState.Dormant, frost.State);
                Assert.AreNotEqual(BossState.Dormant, ember.State);
                world.Hurt(frost, (int)(frost.MaxHealth * 0.65f));
                Run(world, 3);
                Assert.AreEqual(2, frost.Phase);
                Assert.IsFalse(layout.Shifts.Any(s => world.Map[s.X, s.Y] == TileType.IceColumn), "the wall has broken");
                Run(world, 60, () =>
                {
                    foreach (var body in new[] { frost, ember })
                        Assert.IsFalse(world.Map.IsSolid(TileMap.Cell(body.Position.X), TileMap.Cell(body.Position.Y)), $"seed {seed}: {body.Definition.Name} stands in rock at {body.Position}");
                });
            }
        }

        // ---- The two finishers (World.GateTwins.Ultimates.cs, Docs/BossUltimate.md) ----

        static readonly string[] Finishers = { World.FrostMirror, World.DoorVow };

        sealed class Mark
        {
            public Hazard Hazard;
            public string Beat;
            public BrandKind[] Brands; // each player's as it fell
        }

        // A finisher from its first mark to its last, everyone kept alive where each puts them. Told of a mark as it falls.
        static List<Mark> Finish(World world, Boss frost, string id, float seconds, Action each = null, Action<Mark, List<SimEvent>> fell = null)
        {
            var marks = new List<Mark>();
            Assert.IsTrue(world.ForceAttack(frost, id), id);
            var attacks = new[] { frost, frost.Twin }.ToDictionary(b => b.Id, b => b.Definition.Attacks.Single(a => a.Id == id));
            for (int tick = 0; tick < World.Ticks(seconds); tick++)
            {
                List<Mark> down = null;
                var events = Struck(world, World.TickSeconds, () =>
                {
                    each?.Invoke();
                    down = world.Hazards.Where(h => h.Beat != 0 && h.Damage > 0 && h.ResolveTick == world.Tick + 1 && attacks.ContainsKey(h.Source))
                        .Select(h => new Mark { Hazard = h, Beat = attacks[h.Source].BeatAt(h.Beat).Id, Brands = world.Players.Select(p => p.Afflictions.Brand).ToArray() }).ToList();
                });
                marks.AddRange(down);
                foreach (var mark in down) fell?.Invoke(mark, events);
            }
            return marks;
        }

        static bool IsDoor(Mark mark) => mark.Beat.StartsWith("door", StringComparison.Ordinal);

        // The middle of a shaft of that colour, so far out.
        static Vec2 InLight(Hazard door, BrandKind light, int shaft, float far)
        {
            return door.Position + Vec2.FromAngle(door.Direction.Angle + (shaft * 2 + (light == BrandKind.Cold ? 0 : 1)) * MathF.PI / World.VowShafts) * far;
        }

        static BrandKind Not(BrandKind brand) => brand == BrandKind.Cold ? BrandKind.Fire : BrandKind.Cold;

        // Their own hall, awake, the ice between them broken if it is past the first phase.
        static World Hall(ulong seed, int phase, out Boss frost, out Player player)
        {
            frost = InLair(seed, out var world, out _, out player);
            Run(world, World.EnterSeconds + 0.2f);
            player.Position = frost.Home + new Vec2(3, 2);
            Run(world, 8);
            var both = new[] { frost, frost.Twin };
            float left = phase == 2 ? 0.55f : 0.3f;
            foreach (var body in both) world.Hurt(body, (int)(body.Health - body.MaxHealth * left));
            Run(world, 4);
            Assert.AreEqual(phase, frost.Phase);
            foreach (var body in both)
            {
                body.State = BossState.Recover;
                body.StateTicks = 100000;
                body.Score = null;
            }
            Struck(world, World.TintSeconds);
            return world;
        }

        // Every half tile one can walk to in the fight and still be in it: the hall, and the way in as far as the fight goes.
        static List<Vec2> Standable(World world, Boss boss)
        {
            var all = new List<Vec2>();
            var seen = new HashSet<(int, int)> { (0, -8) };
            var next = new Queue<(int X, int Y)>(seen);
            while (next.Count > 0)
            {
                var (x, y) = next.Dequeue();
                all.Add(boss.Home + new Vec2(x, y) * 0.5f);
                foreach (var to in new[] { (x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1) })
                {
                    var at = boss.Home + new Vec2(to.Item1, to.Item2) * 0.5f;
                    if (boss.Arena.Holds(at, 6) && !Collision.Overlaps(world.Map, at, World.PlayerRadius) && seen.Add(to)) next.Enqueue(to);
                }
            }
            return all;
        }

        // Corners, the doorway, the way in as far as the fight goes: what is not even aimed at anyone finds every one of them.
        [Test]
        public void NobodySitsAFinisherOutWhereTheyStand([Values(2, 3)] int phase, [Values(1ul, 2ul, 3ul, 4ul, 5ul, 6ul)] ulong seed)
        {
            var world = Hall(seed, phase, out var frost, out _);
            var ground = Standable(world, frost);
            var (x0, y0, x1, y1) = frost.Arena.Box;
            Assert.Greater(ground.Count(at => at.X < x0 || at.Y < y0 || at.X >= x1 + 1 || at.Y >= y1 + 1), 20, "the way in is looked at too");
            Assert.Greater(ground.Count, 1800);
            foreach (string id in Finishers.Take(phase - 1))
            {
                var marks = Finish(world, frost, id, 11).Where(m => !m.Beat.Contains("drop") && !m.Beat.Contains("spark")).ToList();
                foreach (var brand in id == World.DoorVow ? new[] { BrandKind.Cold, BrandKind.Fire } : new[] { BrandKind.None })
                    foreach (var at in ground)
                    {
                        int door = 0, struck = 0;
                        foreach (var mark in marks)
                        {
                            bool spared = IsDoor(mark) && World.VowLight(at - mark.Hazard.Position, mark.Hazard.Direction, World.VowWide(frost.Definition.Attacks.Single(a => a.Id == id), mark.Hazard.Beat)) == (door % 2 == 0 ? Not(brand) : brand);
                            if (IsDoor(mark)) door++;
                            if (mark.Hazard.Contains(at, 0) && !spared) struck++;
                        }
                        Assert.GreaterOrEqual(struck, id == World.DoorVow ? 4 : 2, $"{id} seed {seed}: {at - frost.Home} {brand}");
                    }
                frost.State = frost.Twin.State = BossState.Recover;
                frost.StateTicks = frost.Twin.StateTicks = 100000;
                Struck(world, 2);
            }
        }

        [Test]
        public void TheEmbersFallWhereTheFrostsLikenessLies([Values(2, 3)] int phase, [Values(1ul, 4ul)] ulong seed)
        {
            var world = Hall(seed, phase, out var frost, out _);
            var marks = Finish(world, frost, World.FrostMirror, 8.4f);
            var hall = Enumerable.Range(0, 53 * 37).Select(i => new Vec2(i % 53 - 26, i / 53 - 18) * 0.5f).ToList();
            // The other's are told as its own row of that shape.
            var embers = marks.Where(m => m.Beat == "lone_bars").GroupBy(m => m.Hazard.ResolveTick).OrderBy(g => g.Key).Select(g => g.ToList()).ToList();
            Assert.AreEqual(4, embers.Count);
            foreach (var (one, ash) in new[] { ("bars", embers[0]), ("bars2", embers[1]), ("bars3", embers[2]) })
            {
                var ice = marks.Where(m => m.Beat == one).ToList();
                Assert.AreEqual(ice.Count, ash.Count, one);
                Assert.Greater(ice.Count, 3, one);
                Assert.IsTrue(ice.All(m => m.Hazard.Source == frost.Id) && ash.All(m => m.Hazard.Source == frost.Twin.Id), "one's and the other's");
                Assert.Greater(ash[0].Hazard.ResolveTick, ice[0].Hazard.ResolveTick);
                int same = hall.Count(at => ice.Any(m => m.Hazard.Contains(frost.Home + at, 0)) == ash.Any(m => m.Hazard.Contains(frost.Home + new Vec2(-at.X, at.Y), 0)));
                Assert.Greater(same, hall.Count * 0.97f, $"{one}: left for right");
                int moved = hall.Count(at => !ice.Any(m => m.Hazard.Contains(frost.Home + at, 0)) && ash.Any(m => m.Hazard.Contains(frost.Home + at, 0)));
                Assert.Greater(moved, hall.Count * 0.1f, $"{one}: what was safe is not");
            }
            var last = marks.Where(m => m.Beat == "last" || embers[3].Contains(m)).ToList();
            Assert.AreEqual(1, last.Select(m => m.Hazard.ResolveTick).Distinct().Count(), "both nights at once");
            var rest = marks.Single(m => m.Beat == "break");
            Assert.Greater(rest.Hazard.ResolveTick, last[0].Hazard.ResolveTick);
            Assert.AreEqual(rest.Hazard.ResolveTick, marks.Max(m => m.Hazard.ResolveTick), "and the glass breaks last of all");
        }

        [Test]
        public void EveryDoorTurnsEveryonesColourOver()
        {
            var world = Awake(out var frost, out _, out _, 3);
            for (int i = 0; i < 3; i++) world.Players[i].Position = Home + new Vec2(i * 4 - 4, -7);
            var doors = Finish(world, frost, World.DoorVow, 11).Where(IsDoor).ToList();
            Assert.AreEqual(9, doors.Count);
            for (int i = 0; i < doors.Count; i++)
                for (int p = 0; p < 3; p++)
                    Assert.AreEqual((i + p) % 2 == 0 ? BrandKind.Cold : BrandKind.Fire, doors[i].Brands[p], $"door {i + 1}, the {p + 1}. of them");
        }

        // One in the light of the colour they do not bear always, and one in that of their own and one between them at one
        // door of every three: no more than one of each three strikes the same one.
        [Test]
        public void OnlyTheLightOfTheOtherColourSpares([Values(0, 1, 2)] int wrong)
        {
            var world = Awake(out var frost, out _, out var wise, 3);
            Player fool = world.Players[1], dark = world.Players[2];
            Hazard Next() => world.Hazards.Where(h => h.SparedOn == World.ByBrand).OrderBy(h => h.ResolveTick).FirstOrDefault();
            float wide = 0;
            int doors = 0;
            Finish(world, frost, World.DoorVow, 11, () =>
            {
                if (!(Next() is Hazard door)) return;
                wide = World.VowWide(frost.Attack, door.Beat);
                // Out from under the sparks, which would be the one of three to strike them.
                float far = world.Hazards.Any(h => h.Shape == HazardShape.Circle && h.Source == frost.Twin.Id) ? 5.5f : 9;
                wise.Position = InLight(door, Not(wise.Afflictions.Brand), 0, far);
                fool.Position = InLight(door, doors % 3 == wrong ? fool.Afflictions.Brand : Not(fool.Afflictions.Brand), 1, far);
                dark.Position = doors % 3 == wrong ? door.Position + Vec2.FromAngle(door.Direction.Angle + MathF.PI * 0.5f) * far : InLight(door, Not(dark.Afflictions.Brand), 2, far);
            }, (mark, events) =>
            {
                if (!IsDoor(mark)) return;
                bool struck = doors++ % 3 == wrong;
                Assert.IsTrue(wide >= 15 && wide <= 24, "a way through, and a narrow one");
                bool Hit(Player p) => events.Any(e => e.Type == SimEventType.Hit && e.Target == p.Id);
                Assert.IsFalse(Hit(wise), $"door {doors}");
                Assert.AreEqual(struck, Hit(fool), $"door {doors}: its own colour");
                Assert.AreEqual(struck, Hit(dark), $"door {doors}: between them");
            });
            Assert.AreEqual(9, doors);
        }

        [Test]
        public void TwoWhoTouchTradeTheirColoursOnceBetweenTwoDoors()
        {
            var world = Awake(out var frost, out _, out var one, 2);
            var other = world.Players[1];
            one.Position = Home + new Vec2(-3, -7);
            other.Position = Home + new Vec2(3, -7);
            Assert.IsTrue(world.ForceAttack(frost, World.DoorVow));
            Struck(world, 0.3f);
            Assert.AreEqual((BrandKind.Cold, BrandKind.Fire), (one.Afflictions.Brand, other.Afflictions.Brand));
            other.Position = one.Position + new Vec2(0.8f, 0);
            Struck(world, 0.1f);
            Assert.AreEqual((BrandKind.Fire, BrandKind.Cold), (one.Afflictions.Brand, other.Afflictions.Brand), "traded");
            Struck(world, 0.8f);
            Assert.AreEqual((BrandKind.Fire, BrandKind.Cold), (one.Afflictions.Brand, other.Afflictions.Brand), "and not back again while they stay");
            Struck(world, 0.6f);
            Assert.AreEqual((BrandKind.Fire, BrandKind.Cold), (one.Afflictions.Brand, other.Afflictions.Brand), "turned by the door, then traded once more");
        }

        // Every warning of a finisher is as long as the frame asks.
        [Test]
        public void TheirFinishersAreToldOfAndEnd()
        {
            var twins = Bosses.Shipped.Find("gate_twins");
            foreach (var (id, down) in new[] { (World.FrostMirror, World.MirrorBrokenSeconds), (World.DoorVow, World.VowBrokenSeconds) })
            {
                var attack = twins.Attacks.Single(a => a.Id == id);
                Assert.IsTrue(attack.Beats.All(b => b.Tell >= 0.8f), id);
                var rule = World.UltimateOf("gate_twins", id);
                Assert.AreEqual(down, rule.DownSeconds, id);
                Assert.IsTrue(rule.Anew.Append(rule.Last).All(beat => attack.Beats.Any(b => b.Id == beat)), id);
                // Its place is only shown so long, from its name on (WorldView.UltimateScene).
                Assert.Less(World.AnnounceSeconds + attack.Beats.Max(b => b.LastLands), 12.9f, id);
            }
        }

        // Out of all of it both are down, and as long as each other; caught in the last of it neither is; and let alone
        // for one of the two the finisher goes out and nobody falls.
        [TestCase("frost_mirror", 3f)]
        [TestCase("door_vow", 5f)]
        public void WithNobodyCaughtBothFall(string id, float seconds)
        {
            foreach (bool caught in new[] { false, true })
            {
                var world = Awake(out var frost, out var ember, out var player);
                player.Position = Home + new Vec2(0, -5);
                var down = new Dictionary<Boss, int> { [frost] = 0, [ember] = 0 };
                string last = World.UltimateOf("gate_twins", id).Last;
                Assert.IsTrue(world.ForceAttack(frost, id));
                for (int i = 0; i < World.Ticks(18); i++)
                {
                    foreach (var body in new[] { frost, ember })
                    {
                        if (body.State == BossState.Stun) down[body]++;
                        if (body.State == BossState.Approach || body.State == BossState.Recover && body.Score == null) (body.State, body.StateTicks) = (BossState.Recover, 1000);
                    }
                    // Nothing reaches them (untouchable is not struck), but for the last if it is to.
                    bool due = world.Hazards.Any(h => h.Beat != 0 && h.Source == frost.Id && h.ResolveTick == world.Tick + 1 && frost.Attack.BeatAt(h.Beat)?.Id == last);
                    player.DodgeTicks = caught && due ? 0 : 5;
                    player.HolyShield = 0;
                    player.Health = 1000000;
                    world.Step();
                    world.TakeEvents();
                }
                foreach (var body in down) Assert.AreEqual(caught ? 0 : World.Ticks(seconds), body.Value, 2, $"{body.Key.Definition.Id} caught {caught}");
            }
        }

        [Test]
        public void OneFellingInTheMiddleOfAFinisherEndsItForBoth([Values("frost_mirror", "door_vow")] string id)
        {
            var world = Awake(out var frost, out var ember, out _);
            Assert.IsTrue(world.ForceAttack(frost, id));
            Struck(world, 4);
            Assert.IsTrue(world.Hazards.Any(h => h.Source == ember.Id || h.Source == frost.Id));
            Fell(world, ember);
            Struck(world, 0.2f);
            Assert.IsFalse(world.Hazards.Any(h => h.Beat != 0 && frost.Definition.Attacks.Single(a => a.Id == id).BeatAt(h.Beat) != null && h.Source == ember.Id), "its marks go with it");
            Assert.AreNotEqual(BossState.Stun, frost.State);
            Assert.IsFalse(frost.Score?.Attack.Id == id, "and the one left does not go on with it");
        }
    }
}
