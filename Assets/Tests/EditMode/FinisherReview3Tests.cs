using System;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // The person's third finisher review (2026-11-29, Docs/FinisherReview3.md): the crown wraith's puddles seep up one
    // every five seconds in its second and third phases, twelve at most (the oldest drying first), and its storm brand
    // strikes five of them at random besides its marks on the players; the crystal queen's prison comes back after ten
    // seconds instead of twelve (recast column); the black knight's judgement reaches nine tiles; the lava titan's rift
    // reaches thirteen with a band round it; and no finisher is laid over a plain blow's marks, nor the other way round.
    public class FinisherReview3Tests
    {
        static readonly Vec2 Spawn = TileMap.Center(20, 5);
        static readonly Vec2 Home = TileMap.Center(20, 26);

        static void Walk(World world, Player player, Vec2 to)
        {
            for (int i = 0; i < 200 && Vec2.Distance(player.Position, to) > 0.001f; i++)
                Assert.IsTrue(world.MovePlayer(player.Id, player.Position + (to - player.Position).ClampLength(1.2f), player.Facing, 10));
        }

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
            for (int i = 0; i < World.Ticks(seconds); i++)
            {
                foreach (var p in world.Players) p.Health = 100000;
                world.Step();
            }
        }

        static void ToPhase(World world, Boss boss, Player player, int phase, float share)
        {
            world.DamageBoss(boss, player.Id, (int)(boss.MaxHealth * share), false);
            Assert.AreEqual(phase, boss.Phase);
            Run(world, boss.Definition.Roar + 0.1f);
        }

        static int Puddles(World world) => world.Props.Count(p => p.Kind == PropKind.Puddle);

        // ---- 1. The wraith's seeping puddles ----

        [Test]
        public void TheWraithsPuddlesSeepUpEveryFiveSecondsFromItsSecondPhase()
        {
            var wraith = Bosses.Shipped.Find("crown_wraith");
            Assert.AreEqual(5f, wraith.Attacks.Single(a => a.Id == "sunken_hands").ForPhase(2).Seep, 1e-4f);
            Assert.AreEqual(5f, wraith.Attacks.Single(a => a.Id == "sunken_hands").ForPhase(3).Seep, 1e-4f);
            var (world, boss, player) = Awake(wraith, Home + new Vec2(0, -6));
            Run(world, 11);
            Assert.AreEqual(0, Puddles(world), "none in its first phase");
            ToPhase(world, boss, player, 2, 0.35f);
            int laid = Puddles(world);
            // Not while its mist hides the hall (its interlude): one every five seconds of the fight besides.
            int fighting = 0;
            for (int i = 0; i < World.Ticks(5 * 4 + 0.5f); i++)
            {
                if (boss.State != BossState.Interlude) fighting++;
                Run(world, World.TickSeconds);
            }
            int seeps = fighting / World.Ticks(5);
            Assert.GreaterOrEqual(seeps, 2);
            Assert.That(Puddles(world) - laid, Is.InRange(seeps, seeps + 1), "one every five seconds");
        }

        [Test]
        public void NoMoreThanTwelvePuddlesTheOldestDryingFirst()
        {
            var (world, boss, player) = Awake(Bosses.Shipped.Find("crown_wraith"), Home + new Vec2(0, -6));
            ToPhase(world, boss, player, 2, 0.35f);
            int oldest = world.Props.Where(p => p.Kind == PropKind.Puddle).Min(p => p.Id);
            Assert.IsTrue(world.ForcePuddles(boss, 20));
            Assert.AreEqual(World.MostPuddles, Puddles(world));
            Assert.AreEqual(12, World.MostPuddles);
            Assert.IsFalse(world.Props.Any(p => p.Id == oldest), "the oldest dried first");
            Run(world, 5.5f);
            Assert.AreEqual(World.MostPuddles, Puddles(world), "still twelve as another seeps");
        }

        // ---- 2. The storm brand strikes five puddles too ----

        [Test]
        public void TheStormBrandAlsoStrikesFivePuddlesAtRandomAndItsFloodKeepsToTwelve()
        {
            var (world, boss, player) = Awake(Bosses.Shipped.Find("crown_wraith"), Home + new Vec2(0, -6));
            ToPhase(world, boss, player, 3, 0.6f);
            Assert.IsTrue(world.ForcePuddles(boss, World.MostPuddles));
            Assert.IsTrue(world.ForceAttack(boss, "storm_brand", announce: true));
            Assert.AreEqual(World.MostPuddles, Puddles(world), "the flood's seven keep to twelve too");
            Run(world, World.AnnounceSeconds + 0.05f);
            Assert.AreEqual(BossState.Telegraph, boss.State);
            var brand = boss.Attack;
            var puddles = world.Props.Where(p => p.Kind == PropKind.Puddle).ToList();
            // A bolt as heavy as the brand's, centred on a puddle: five of them, burst wider in the water.
            var bolts = world.Hazards.Where(h => h.Source == boss.Id && h.Damage == brand.Damage
                && puddles.Any(p => Vec2.Distance(p.Position, h.Position) < 1e-3f)).ToList();
            Assert.AreEqual(World.FloodBolts, bolts.Count);
            Assert.IsTrue(bolts.All(b => Math.Abs(b.Size - brand.Radius * World.FloodGrow) < 1e-4f), "as wide as the sheet says, in the water too");
            // Still the marks on the player besides.
            Assert.GreaterOrEqual(world.Hazards.Count(h => h.Source == boss.Id && h.Damage == brand.Damage), World.FloodBolts + brand.Count);
        }

        [Test]
        public void WithFewerPuddlesTheBrandStrikesAsManyAsThereAre()
        {
            var sheet = Bosses.Parse(
                Bosses.BossesHeader.TrimEnd('\n') + ",element,tempo,finisher_rest,edge,props,rage,interlude\n" + "dummy,허수아비,100000,50,0,2,1,66|33,1,3,100,lightning,,,,,,\n",
                Bosses.AttacksHeader.TrimEnd('\n') + ",warn,pool,follow,boost,pull,after\n"
                + "dummy,brand,brand,,circle,each,1.4,100,1.4,,,,1,,,1,0,,strong,,,2:flood=1,,\n"
                + "dummy,idle,idle,,circle,nearest,9,1,0.5,,,,1,,,9,1,,,,,,,\n");
            Assert.IsTrue(sheet.Success, string.Join("\n", sheet.Errors));
            var definition = sheet.Find("dummy");
            var (world, boss, player) = Awake(definition, Home + new Vec2(0, -6));
            ToPhase(world, boss, player, 2, 0.4f);
            Assert.IsTrue(world.ForcePuddles(boss, 2));
            // Its flood spills one more: three puddles, a bolt in each (not five), besides the mark on the player.
            Assert.IsTrue(world.ForceAttack(boss, "brand"));
            var puddles = world.Props.Where(p => p.Kind == PropKind.Puddle).ToList();
            Assert.AreEqual(3, puddles.Count);
            Assert.IsTrue(puddles.All(p => world.Hazards.Any(h => h.Damage == 100 && Vec2.Distance(h.Position, p.Position) < 1e-3f)));
            Assert.AreEqual(4, world.Hazards.Count(h => h.Damage == 100 && h.Source == boss.Id));
        }

        // ---- 3. The prison's own recast ----

        [Test]
        public void ThePrisonComesBackAfterTenSecondsTheConstellationAfterTwelve()
        {
            var queen = Bosses.Shipped.Find("crystal_queen");
            var prison = queen.Attacks.Single(a => a.Id == "prison");
            Assert.AreEqual(10f, prison.Recast, 1e-4f);
            Assert.AreEqual(0f, queen.Attacks.Single(a => a.Id == "shard_hail").Recast, 1e-4f);
            var (world, boss, player) = Awake(queen, Home + new Vec2(0, -6));
            ToPhase(world, boss, player, 2, 0.35f);
            Assert.IsTrue(world.ForceAttack(boss, "prison"));
            long cast = boss.FinisherCast[prison];
            bool ReadyAt(float seconds)
            {
                while (world.Tick < cast + World.Ticks(seconds)) Run(world, World.TickSeconds);
                boss.FinisherCast[prison] = cast;
                boss.FinisherOn = null;
                boss.FinisherFree = 0;
                return world.FinisherReady(boss, prison);
            }
            Assert.IsFalse(ReadyAt(9.9f), "not before ten seconds");
            Assert.IsTrue(ReadyAt(10.05f), "ten, not twelve");
        }

        [Test]
        public void ARecastIsOnlyForAFinisherAndNoShorterThanTheGap()
        {
            string Sheet(string warn, string recast) =>
                Bosses.AttacksHeader.TrimEnd('\n') + ",warn,pool,follow,boost,pull,after,recast\n"
                + $"dummy,a,a,,circle,nearest,1,10,1,,,,1,,,1,10,,{warn},,,,,,{recast}\n";
            string bosses = Bosses.BossesHeader.TrimEnd('\n') + "\n" + "dummy,허수아비,100000,50,0,2,1,66|33,1,3,100\n";
            Assert.IsTrue(Bosses.Parse(bosses, Sheet("strong", "10")).Success);
            Assert.IsFalse(Bosses.Parse(bosses, Sheet("", "10")).Success, "not on a plain blow");
            Assert.IsFalse(Bosses.Parse(bosses, Sheet("strong", "3")).Success, "not shorter than the gap");
        }

        // ---- 4. The judgement reaches nine tiles, and since it is six plates the whole of the hall ----

        [Test]
        public void TheJudgementReachesNineTilesAndMoreAndStillDooms()
        {
            var judgement = Bosses.Shipped.Find("black_knight").Attacks.Single(a => a.Id == "judgement");
            var hammer = judgement.Beats.Single(b => b.Id == "hammer");
            Assert.GreaterOrEqual(hammer.Size, 9f);
            Assert.AreEqual(1f, hammer.Share, 1e-4f, "the whole of it");
            Assert.IsTrue(judgement.Doom);
            Assert.AreEqual(AttackWarning.Strong, judgement.Warning);
        }

        // ---- 5. The rift's longer arms and its band ----

        [Test]
        public void TheRiftsArmsReachThirteenAndABandFromSevenLandsWithThem()
        {
            var titan = Bosses.Shipped.Find("lava_titan");
            var rift = titan.Attacks.Single(a => a.Id == "rift");
            Assert.AreEqual(13f, rift.Length, 1e-4f);
            Assert.AreEqual(7f, rift.ForPhase(2).Band, 1e-4f);
            Assert.AreEqual(7f, rift.ForPhase(3).Band, 1e-4f);
            var (world, boss, player) = Awake(titan, Home + new Vec2(0, -6));
            ToPhase(world, boss, player, 2, 0.35f);
            Assert.IsTrue(world.ForceAttack(boss, "rift"));
            var ring = world.Hazards.Single(h => h.Source == boss.Id && h.Shape == HazardShape.Ring);
            Assert.AreEqual(13f, ring.Size, 1e-4f);
            Assert.AreEqual(7f, ring.Width, 1e-4f);
            var arms = world.Hazards.Where(h => h.Source == boss.Id && h.Shape == HazardShape.Line && h.Damage > 0).ToList();
            Assert.AreEqual(8, arms.Count);
            Assert.IsTrue(arms.All(a => Math.Abs(a.Size - (13 - rift.Radius)) < 1e-4f), "arms out to thirteen");
            Assert.IsTrue(arms.All(a => a.Group == ring.Group && a.Group != 0), "one blow");
        }

        [Test]
        public void StandingOnAnArmInTheBandIsStruckOnce()
        {
            float Struck(bool onArm)
            {
                var (world, boss, player) = Awake(Bosses.Shipped.Find("lava_titan"), Home + new Vec2(0, -6));
                ToPhase(world, boss, player, 2, 0.35f);
                Assert.IsTrue(world.ForceAttack(boss, "rift"));
                var ring = world.Hazards.Single(h => h.Source == boss.Id && h.Shape == HazardShape.Ring);
                var arm = world.Hazards.First(h => h.Source == boss.Id && h.Shape == HazardShape.Line && h.Damage > 0);
                // Eight tiles out: on an arm, or half way between two (22.5 degrees round).
                var way = onArm ? arm.Direction : Vec2.FromAngle(MathF.Atan2(arm.Direction.Y, arm.Direction.X) + MathF.PI / 8);
                var spot = ring.Position + way * 8;
                player.Position = spot;
                player.Health = 100000;
                float before = player.Health;
                long resolve = ring.ResolveTick;
                while (world.Tick < resolve) { player.Position = spot; world.Step(); }
                return before - player.Health;
            }
            float between = Struck(false);
            Assert.Greater(between, 0, "the band reaches past the arms");
            Assert.AreEqual(between, Struck(true), 1, "an arm in the band is the same one blow");
        }

        // ---- 6. A finisher is not laid over a plain blow's marks, nor a plain blow over a finisher's ----

        static BossDefinition Pair()
        {
            var sheet = Bosses.Parse(
                Bosses.BossesHeader.TrimEnd('\n') + ",element,tempo,finisher_rest,edge,props,rage,interlude\n" + "dummy,허수아비,100000,50,0,2,1,66|33,1,3,100,,,,,,,\n",
                Bosses.AttacksHeader.TrimEnd('\n') + ",warn,pool,follow,boost,pull,after\n"
                + "dummy,slow,slow,,circle,nearest,3,10,1.5,,,,1,,,0.2,10,,,,,,,\n"
                + "dummy,fin,fin,,circle,nearest,1.5,20,2,,,,1,,,0.2,10,,strong,,,,,\n");
            Assert.IsTrue(sheet.Success, string.Join("\n", sheet.Errors));
            return sheet.Find("dummy");
        }

        [Test]
        public void AFinisherIsNamedUntilThePlainBlowsMarksBeforeItAreOver()
        {
            var (world, boss, player) = Awake(Pair(), Home + new Vec2(0, -4));
            Assert.IsTrue(world.ForceAttack(boss, "slow"));
            long slowLands = world.Hazards.Where(h => h.Source == boss.Id && h.Damage == 10).Max(h => h.ResolveTick);
            // Named as one chosen in a fight would be, with the plain blow's mark still to land in three seconds.
            Assert.IsTrue(world.ForceAttack(boss, "fin", announce: true, keepMarks: true));
            Assert.AreEqual(BossState.Announce, boss.State);
            while (boss.State == BossState.Announce && world.Tick < slowLands + World.Ticks(2)) Run(world, World.TickSeconds);
            Assert.GreaterOrEqual(world.Tick, slowLands, "named until the plain blow has landed (not one second)");
            Assert.AreEqual(BossState.Telegraph, boss.State);
            Assert.IsTrue(world.Hazards.Any(h => h.Source == boss.Id && h.Damage == 20), "then laid");
            Assert.IsFalse(world.Hazards.Any(h => h.Source == boss.Id && h.Damage == 10), "alone");
            Assert.AreEqual(0, boss.MarkOverlaps);
        }

        [Test]
        public void APlainBlowWaitsForAFinishersMarksAndAForcedFinisherClearsThePlainOnes()
        {
            var (world, boss, player) = Awake(Pair(), Home + new Vec2(0, -4));
            // Over a fight of choosing for itself, nothing is laid over the other kind.
            for (int i = 0; i < World.Ticks(60); i++)
            {
                Run(world, World.TickSeconds);
                bool plain = world.Hazards.Any(h => h.Source == boss.Id && h.Damage == 10);
                bool finisher = world.Hazards.Any(h => h.Source == boss.Id && h.Damage == 20);
                Assert.IsFalse(plain && finisher, "never both at once");
            }
            Assert.AreEqual(0, boss.MarkOverlaps);
            // A finisher's marks still to land: the plain blow chosen after waits for them.
            Assert.IsTrue(world.ForceAttack(boss, "fin"));
            long lands = world.Hazards.Where(h => h.Source == boss.Id && h.Damage == 20).Max(h => h.ResolveTick);
            while (world.Tick < lands)
            {
                Run(world, World.TickSeconds);
                Assert.IsFalse(world.Hazards.Any(h => h.Source == boss.Id && h.Damage == 10), "nothing plain over it");
            }
            // For the playtests' pictures: laid at once, a finisher clears the plain marks still to land.
            Assert.IsTrue(world.ForceAttack(boss, "slow"));
            Assert.IsTrue(world.ForceAttack(boss, "fin"));
            Assert.IsFalse(world.Hazards.Any(h => h.Source == boss.Id && h.Damage == 10));
        }

        // The core burst clip (Docs/Screenshots/finisher-gif/cave_warden-p3-core_burst.gif): the warden's sweep and the
        // shockwave rings round it were still to land over the pillars' shade as the burst was laid.
        [Test]
        public void TheCoreBurstsShadeHasNoPlainBlowStillToLandOnIt()
        {
            bool PlainLeft(World world, Boss boss) => world.Hazards.Any(h => h.Source == boss.Id && !h.Lingers && h.Damage > 0
                && h.Cause > 0 && boss.Definition.Attacks[h.Cause - 1].Warning != AttackWarning.Strong);
            foreach (bool named in new[] { true, false })
            {
                var (world, boss, player) = Awake(Bosses.Shipped.Find("cave_warden"), Home + new Vec2(0, -3));
                ToPhase(world, boss, player, 3, 0.6f);
                Assert.IsTrue(world.ForceAttack(boss, "shockwave"));
                Assert.IsTrue(world.ForceAttack(boss, "sweep"));
                Assert.IsTrue(PlainLeft(world, boss));
                Assert.IsTrue(world.ForceAttack(boss, "core_burst", announce: named));
                for (int i = 0; i < World.Ticks(4) && boss.State != BossState.Telegraph; i++) Run(world, World.TickSeconds);
                Assert.AreEqual(BossState.Telegraph, boss.State);
                Assert.AreEqual("core_burst", boss.Attack.Id);
                Assert.IsFalse(PlainLeft(world, boss), "used for a picture, it cleared them");
            }
        }

        // Finisher review 4 (2026-11-29, Docs/FinisherReview4.md): in the same clip a falling-rock mark and a sweep came
        // 0.7 seconds after the burst had landed, while the player was still coming out of the pillar's shade. Chosen in
        // a fight, the burst now leaves a breath (World.FinisherBreath) before any plain blow's telegraph.
        [Test]
        public void TheCoreBurstLeavesABreathBeforeThePlainBlowAfterIt()
        {
            foreach (bool breathe in new[] { true, false })
            {
                var warden = Bosses.Shipped.Find("cave_warden");
                var (world, boss, player) = Awake(warden, Home + new Vec2(0, -3));
                world.Breathe = breathe;
                ToPhase(world, boss, player, 3, 0.6f);
                for (int i = 0; i < World.Ticks(5) && boss.State != BossState.Approach; i++) Run(world, World.TickSeconds);
                Assert.IsTrue(world.ForceAttack(boss, "core_burst", announce: true, keepMarks: true));
                bool Plain(Hazard h) => h.Source == boss.Id && !h.Lingers && h.Cause > 0 && warden.Attacks[h.Cause - 1].Warning != AttackWarning.Strong;
                bool Burst(Hazard h) => h.Source == boss.Id && h.Cause > 0 && warden.Attacks[h.Cause - 1].Id == "core_burst" && h.Damage > 0;
                var seen = new System.Collections.Generic.HashSet<Hazard>(world.Hazards);
                long landed = -1, next = -1;
                for (int i = 0; i < World.Ticks(12) && next < 0; i++)
                {
                    // Behind the pillar's shade, then out of it as the burst lands.
                    if (world.Hazards.Any(Burst)) landed = world.Tick;
                    if (landed >= 0 && world.Hazards.Any(h => !seen.Contains(h) && Plain(h))) next = world.Tick;
                    foreach (var h in world.Hazards) seen.Add(h);
                    Run(world, World.TickSeconds);
                }
                Assert.GreaterOrEqual(landed, 0, "the burst was laid");
                Assert.GreaterOrEqual(next, 0, "a plain blow came after it");
                float gap = (next - landed) / (float)World.TicksPerSecond;
                if (breathe) Assert.GreaterOrEqual(gap, World.FinisherBreath, "a breath after the burst before the next blow is marked");
                else Assert.Less(gap, World.FinisherBreath, "before: the next blow came at once");
            }
        }

        // The other way round (the person's second ask): a plain blow lands and the finisher's telegraph waited only for
        // that (finisher review 3), 0.03 s after it at the least. Now it holds its name up a breath after the blow, its
        // one second of name counting towards it.
        [Test]
        public void TheCoreBurstWaitsABreathAfterThePlainBlowBeforeIt()
        {
            foreach (bool breathe in new[] { true, false })
            {
                var warden = Bosses.Shipped.Find("cave_warden");
                var (world, boss, player) = Awake(warden, Home + new Vec2(0, -3));
                world.BreatheBefore = breathe;
                ToPhase(world, boss, player, 3, 0.6f);
                Assert.IsTrue(world.ForceAttack(boss, "shockwave"));
                Assert.IsTrue(world.ForceAttack(boss, "core_burst", announce: true, keepMarks: true));
                bool Plain(Hazard h) => h.Source == boss.Id && !h.Lingers && h.Damage > 0 && h.Cause > 0 && warden.Attacks[h.Cause - 1].Warning != AttackWarning.Strong;
                long landed = -1, laid = -1;
                for (int i = 0; i < World.Ticks(8) && laid < 0; i++)
                {
                    if (world.Hazards.Any(Plain)) landed = world.Tick;
                    if (boss.State == BossState.Telegraph && boss.Attack.Id == "core_burst") laid = world.Tick;
                    Run(world, World.TickSeconds);
                }
                Assert.GreaterOrEqual(landed, 0, "the shockwave was marked");
                Assert.Greater(laid, landed, "the burst after it");
                float gap = (laid - landed) / (float)World.TicksPerSecond;
                if (breathe) Assert.GreaterOrEqual(gap, World.FinisherBreath - World.TickSeconds, "a breath after the shockwave before the burst is marked");
                else Assert.Less(gap, World.FinisherBreath - World.TickSeconds, "before: the burst came as the shockwave landed");
            }
        }

        // Its length is the sheet's (breath column), only on a finisher, no longer than the gap between two finishers.
        [Test]
        public void ABreathIsOnlyForAFinisherAndNoLongerThanTheGap()
        {
            string Sheet(string warn, string breath) =>
                Bosses.AttacksHeader.TrimEnd('\n') + ",warn,pool,follow,boost,pull,after,recast,breath\n"
                + $"dummy,a,a,,circle,nearest,1,10,1,,,,1,,,1,10,,{warn},,,,,,,{breath}\n";
            string bosses = Bosses.BossesHeader.TrimEnd('\n') + "\n" + "dummy,허수아비,100000,50,0,2,1,66|33,1,3,100\n";
            var parsed = Bosses.Parse(bosses, Sheet("strong", "2.5"));
            Assert.IsTrue(parsed.Success);
            Assert.AreEqual(2.5f, parsed.Find("dummy").Attacks[0].Breath, 1e-4f);
            Assert.IsFalse(Bosses.Parse(bosses, Sheet("", "2")).Success, "not on a plain blow");
            Assert.IsFalse(Bosses.Parse(bosses, Sheet("strong", "6")).Success, "not longer than the gap");
            Assert.IsTrue(Bosses.Shipped.Bosses.SelectMany(b => b.Attacks).All(a => a.Breath == 0), "every boss at World.FinisherBreath for now");
        }

        // ---- 7. Wider puddles and a brand twice as wide still leave dry floor ----

        [Test]
        public void TheWiderFloodStillLeavesDryFloor()
        {
            var wraith = Bosses.Shipped.Find("crown_wraith");
            Assert.AreEqual(World.PuddleRadius * 1.5f, World.PuddleRadiusOf(wraith), 1e-4f, "half again as wide");
            Assert.AreEqual(World.PuddleRadius, World.PuddleRadiusOf(Bosses.Shipped.Find("tide_serpent")), 1e-4f, "the serpent's as before");
            Assert.AreEqual(2.8f, wraith.Attacks.Single(a => a.Id == "storm_brand").Radius, 1e-4f, "twice as wide");
            float sum = 0, least = 1;
            for (int seed = 1; seed <= 10; seed++)
            {
                var world = new World(Maps.Room(40), Spawn, Monsters.Shipped, (ulong)seed, new WorldConfig { EnemyTarget = 0 });
                var boss = world.PlaceBoss(wraith, Home, 10);
                var player = world.AddPlayer("a", null);
                Walk(world, player, Home + new Vec2(0, -4));
                world.Step();
                ToPhase(world, boss, player, 3, 0.6f);
                Assert.IsTrue(world.Props.Where(p => p.Kind == PropKind.Puddle).All(p => Math.Abs(p.Radius - World.PuddleRadiusOf(wraith)) < 1e-4f));
                // The worst: twelve puddles down as it is named.
                world.ForcePuddles(boss, World.MostPuddles);
                Assert.IsTrue(world.ForceAttack(boss, "storm_brand"));
                var marks = world.Hazards.Where(h => h.Source == boss.Id && h.Damage > 0 && !h.Lingers).ToList();
                int total = 0, dry = 0;
                for (float x = -9.5f; x <= 9.5f; x += 0.25f)
                    for (float y = -9.5f; y <= 9.5f; y += 0.25f)
                    {
                        if (x * x + y * y > 9.6f * 9.6f) continue;
                        total++;
                        if (!marks.Any(h => h.Contains(Home + new Vec2(x, y), World.PlayerRadius))) dry++;
                    }
                Assert.AreEqual(World.MostPuddles, world.Props.Count(p => p.Kind == PropKind.Puddle), "twelve fit");
                sum += dry / (float)total;
                least = Math.Min(least, dry / (float)total);
            }
            TestContext.Progress.WriteLine($"dry floor: {sum / 10:P0} on average, {least:P0} at least");
            Assert.Greater(sum / 10, 0.15f, "a sixth of the floor dry on average");
            Assert.Greater(least, 0.08f, "never all of it struck");
        }
    }
}
