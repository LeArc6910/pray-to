using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // What poison, darkness and light leave behind, on monsters and bosses and on players (Docs/ElementRework.md 2.2), and
    // the classes that lean on them (section 5).
    public class ElementMarkTests
    {
        static readonly MonsterDefinition Dummy = Monsters.Dummy;
        static readonly Vec2 East = new Vec2(1, 0);

        static World Room(int size = 30) =>
            new World(Maps.Room(size), TileMap.Center(size / 2, size / 2), Monsters.Shipped, 1, new WorldConfig { EnemyTarget = 0 }, Gear.Data);

        static List<SimEvent> Run(World world, float seconds)
        {
            var events = new List<SimEvent>();
            for (int i = 0; i < World.Ticks(seconds); i++)
            {
                world.Step();
                events.AddRange(world.TakeEvents());
            }
            return events;
        }

        static int Lost(Enemy enemy, System.Action strike)
        {
            float before = enemy.Health;
            strike();
            return (int)System.MathF.Round(before - enemy.Health);
        }

        static Player With(World world, string classId, string weapon, params string[] ids)
        {
            var player = world.AddPlayer("a", Gear.Wearing(weapon), Classes.Shipped.Find(classId));
            player.Experience = Leveling.TotalFor(45);
            World.TeachAll(player, SkillRules.MaxRank);
            var natural = ClassRules.AllSkillsFor(player.Classes);
            var order = ids.Select(id => natural.FindIndex(s => s.Id == id)).ToList();
            order.AddRange(Enumerable.Range(0, natural.Count).Where(i => !order.Contains(i) && !natural[i].IsPassive)
                .Take(ClassRules.SkillSlots - order.Count));
            player.ChangeKit(player.Classes, order);
            foreach (var skill in player.Skills) player.ClearCooldown(skill);
            player.Mana = 1000;
            player.Facing = East;
            world.Step();
            return player;
        }

        static bool Use(World world, Player player, string id, Vec2? aim = null) =>
            world.UseSkill(player.Id, player.Skills.ToList().FindIndex(s => s.Id == id), aim ?? East);

        [Test]
        public void PoisonStacksToFiveHurtsOverSixSecondsAndSoftensArmor()
        {
            var world = Room();
            var player = world.AddPlayer("a", Gear.Wearing("copper_sword"));
            var dummy = world.SpawnEnemy(Dummy, player.Position + new Vec2(6, 0));
            int dealt = Lost(dummy, () => world.Hurt(dummy, player, 200, SkillTag.Poison));
            Assert.AreEqual(1, dummy.Afflictions.VenomStacks);
            float before = dummy.Health;
            Run(world, World.VenomStackSeconds + 0.1f);
            Assert.AreEqual(dealt * World.VenomHitShare, before - dummy.Health, 1.5f, "its share over six seconds");
            Assert.AreEqual(0, dummy.Afflictions.VenomStacks, "and it is over");

            for (int i = 0; i < 8; i++) world.Hurt(dummy, player, 1, SkillTag.Poison);
            Assert.AreEqual(Afflictions.MaxVenom, dummy.Afflictions.VenomStacks);

            var beetle = Monsters.Shipped.Monsters.OrderByDescending(m => m.Armor).First();
            var hard = world.SpawnEnemy(beetle, player.Position + new Vec2(-6, 0));
            int plain = Lost(hard, () => world.Hurt(hard, player, 100));
            hard.Health = hard.MaxHealth;
            for (int i = 0; i < 5; i++) hard.Afflictions.Envenom(0, World.Ticks(5), player.Id);
            Assert.Greater(Lost(hard, () => world.Hurt(hard, player, 100)), plain, "ten percent less armor");
        }

        // The stacks renew what is left rather than adding to it: five light poisons after a strong one hurt no more.
        [Test]
        public void APoisonTakesThePlaceOfWhatIsLeftOnlyWhenItIsMore()
        {
            var world = Room();
            var player = world.AddPlayer("a", Gear.Wearing("copper_sword"));
            var dummy = world.SpawnEnemy(Dummy, player.Position + new Vec2(6, 0));
            dummy.Afflictions.Envenom(100, World.Ticks(6), player.Id);
            dummy.Afflictions.Envenom(10, World.Ticks(6), player.Id);
            float before = dummy.Health;
            Run(world, 6.1f);
            Assert.AreEqual(100, before - dummy.Health, 1.5f);
        }

        [Test]
        public void DarknessWeakensWhatItStrikesAndFeedsTheStrikerUpToALimit()
        {
            var world = Room();
            var player = world.AddPlayer("a", Gear.Wearing("copper_sword"));
            var enemy = world.SpawnEnemy(Dummy, player.Position + new Vec2(6, 0));
            Run(world, 1.1f);
            enemy.Health = 100000;
            int whole = world.Hurt(player, enemy, 60);
            player.Health = player.Stats.MaxHealth / 2;
            float before = player.Health;
            int dealt = Lost(enemy, () => world.Hurt(enemy, player, 20, SkillTag.Dark));
            Assert.IsTrue(enemy.Afflictions.Weakened);
            Assert.AreEqual(dealt * World.DarkLeech, player.Health - before, 0.1f);
            before = player.Health;
            for (int i = 0; i < 5; i++) world.Hurt(enemy, player, 5000, SkillTag.Dark);
            Assert.That(player.Health - before, Is.LessThanOrEqualTo(player.Stats.MaxHealth * World.DarkLeechMost + 0.01f), "no more than its share a second");
            player.Health = player.Stats.MaxHealth;
            Assert.AreEqual(whole * (1 - World.WeakShare), world.Hurt(player, enemy, 60), 1f);
            enemy.Afflictions.WeakTicks = 0;
            Assert.AreEqual(whole, world.Hurt(player, enemy, 60));
        }

        [Test]
        public void LightMarksWhatItStrikesToTakeMoreFromEveryone()
        {
            var world = Room();
            var player = world.AddPlayer("a", Gear.Wearing("copper_sword"));
            var friend = world.AddPlayer("b", Gear.Wearing("copper_sword"));
            var dummy = world.SpawnEnemy(Dummy, player.Position + new Vec2(6, 0));
            int plain = Lost(dummy, () => world.Hurt(dummy, friend, 100));
            world.Hurt(dummy, player, 10, SkillTag.Holy);
            world.Hurt(dummy, player, 10, SkillTag.Holy);
            Assert.IsTrue(dummy.Afflictions.Lit);
            Assert.AreEqual(plain * (1 + World.LitShare), Lost(dummy, () => world.Hurt(dummy, friend, 100)), 2f, "once, however often");
            Run(world, World.LitSeconds + 0.1f);
            Assert.IsFalse(dummy.Afflictions.Lit);
        }

        // Every element has its mark on the players it hits.
        [TestCase("crystal_wisp", SkillTag.Lightning)]
        [TestCase("sand_scorpion", SkillTag.Poison)]
        [TestCase("shadow_stalker", SkillTag.Dark)]
        [TestCase("glow_shooter", SkillTag.Holy)]
        public void MonstersLeaveTheirElementOnThePlayersTheyHit(string id, SkillTag element)
        {
            var kind = Monsters.Shipped.Find(id);
            Assert.AreEqual(element, kind.Element);
            var world = Room();
            var player = world.AddPlayer("a", Gear.Wearing("copper_sword"));
            world.SpawnEnemy(kind, player.Position + new Vec2(1.2f, 0));
            bool Marked() => element switch
            {
                SkillTag.Lightning => player.Afflictions.Shocked,
                SkillTag.Poison => player.Afflictions.PoisonTicks > 0,
                SkillTag.Dark => player.Afflictions.Weakened,
                _ => player.Afflictions.Lit,
            };
            for (int i = 0; i < World.Ticks(12) && !Marked(); i++)
            {
                player.Health = player.Stats.MaxHealth;
                world.Step();
                world.TakeEvents();
            }
            Assert.IsTrue(Marked());
            if (element != SkillTag.Poison) Assert.AreNotEqual(0, player.Afflictions.MarkBits);
        }

        [Test]
        public void AShockedPlayersWaitsRunSlower()
        {
            int Left(bool shocked)
            {
                var world = Room();
                var mage = With(world, "fire_mage", "copper_staff", "fireball");
                Assert.IsTrue(Use(world, mage, "fireball"));
                int slot = mage.Skills.ToList().FindIndex(s => s.Id == "fireball");
                int from = mage.CooldownTicks(slot);
                for (int i = 0; i < 20; i++)
                {
                    if (shocked) mage.Afflictions.ShockTicks = 10;
                    world.Step();
                }
                return from - mage.CooldownTicks(slot);
            }
            Assert.AreEqual(20, Left(false));
            Assert.AreEqual(20 * (1 - World.PlayerShockShare), Left(true), 0.01f);
        }

        // 쇠약 takes World.WeakHealing off what heals, 심판 World.JudgedShield off a new shield.
        [Test]
        public void AWeakenedPlayerHealsLessAndAJudgedOnesShieldIsThinner()
        {
            (float Healed, float Shield) With2(bool marked)
            {
                var world = Room();
                var priest = With(world, "priest", "copper_staff", "heal", "holy_shield");
                priest.Health = 1;
                if (marked) (priest.Afflictions.WeakTicks, priest.Afflictions.LitTicks) = (1000, 1000);
                Assert.IsTrue(Use(world, priest, "holy_shield"));
                for (int i = 0; i < World.Ticks(1); i++) world.Step();
                float shield = priest.HolyShield;
                priest.Health = 1;
                Assert.IsTrue(Use(world, priest, "heal"));
                return (priest.Health - 1, shield);
            }
            var plain = With2(false);
            var marked = With2(true);
            Assert.Greater(plain.Healed, 0);
            Assert.Greater(plain.Shield, 0);
            Assert.AreEqual(plain.Healed * (1 - World.WeakHealing), marked.Healed, plain.Healed * 0.02f);
            Assert.AreEqual(plain.Shield * (1 - World.JudgedShield), marked.Shield, plain.Shield * 0.02f);
        }

        [Test]
        public void ACleanseTakesEveryMarkOff()
        {
            var world = Room();
            var priest = With(world, "priest", "copper_staff", "purify");
            var afflictions = priest.Afflictions;
            (afflictions.ShockTicks, afflictions.WeakTicks, afflictions.LitTicks, afflictions.PoisonTicks, afflictions.PoisonBite) = (1000, 1000, 1000, 1000, 1);
            Assert.IsTrue(Use(world, priest, "purify"));
            Assert.AreEqual(0, afflictions.MarkBits);
            Assert.AreEqual(0, afflictions.PoisonTicks);
        }

        [Test]
        public void TheSnapshotTellsTheMarks()
        {
            var afflictions = new Afflictions { WeakTicks = 5, LitTicks = 5, ShockTicks = 5 };
            for (int i = 0; i < 4; i++) afflictions.Envenom(10, 60, 1);
            ushort flags = BossFlags.WithAfflictions(BossFlags.WithStacks(BossFlags.Raging, 3), afflictions);
            var self = new SelfState(0, new Vec2(1, 1), 50, 100, 5, marks: afflictions.MarkBits);
            var boss = new EntityState(7, EntityKind.Boss, 0, new Vec2(2, 2), new Vec2(0, -1), 10, 10, 0, flags: flags);
            var back = SnapshotMessage.Decode(new SnapshotMessage(1, self, new[] { boss }, new ProjectileState[0], new HazardState[0], new SimEvent[0]).Encode());
            Assert.AreEqual(ElementMarkBits.Shocked | ElementMarkBits.Weakened | ElementMarkBits.Judged, back.Self.Marks);
            int seen = back.Entities[0].Flags;
            Assert.AreEqual(4, BossFlags.VenomOf((ushort)seen));
            Assert.AreEqual(3, BossFlags.StacksOf((ushort)seen));
            Assert.AreNotEqual(0, seen & BossFlags.Weakened);
            Assert.AreNotEqual(0, seen & BossFlags.Lit);
            Assert.AreNotEqual(0, seen & BossFlags.Raging);
        }

        // ---- The classes (section 5) ----

        [TestCase("priest", SkillTag.Holy)]
        [TestCase("necromancer", SkillTag.Dark)]
        [TestCase("alchemist", SkillTag.Poison)]
        [TestCase("fire_mage", SkillTag.Fire)]
        [TestCase("cryomancer", SkillTag.Cold)]
        [TestCase("storm_caller", SkillTag.Lightning)]
        public void EachElementHasItsClass(string id, SkillTag element)
        {
            var world = Room();
            var player = With(world, id, "copper_staff");
            Assert.Greater(player.Stats.DamageFor(SkillTag.Magic | element), player.Stats.DamageFor(SkillTag.Magic), "its passive");
            Assert.That(ClassRules.AllSkillsFor(player.Classes).Count(s => (s.Tags & element) != 0), Is.GreaterThanOrEqualTo(2), "and skills of it");
        }

        [Test]
        public void TheSummonersSpiritsStrikeWithFrostWhenForked()
        {
            var world = Room();
            var player = With(world, "summoner", "copper_staff", "spirits");
            player.Forks[Classes.Skill("spirits")] = 2;
            var dummy = world.SpawnEnemy(Dummy, player.Position + new Vec2(3, 0));
            Assert.IsTrue(Use(world, player, "spirits"));
            Run(world, 6);
            Assert.IsTrue(dummy.Afflictions.Chilled || dummy.Afflictions.FrostStacks > 0);
            Assert.IsFalse(dummy.Afflictions.Burning);
        }

        [Test]
        public void AWardAndTheGuardSongTurnElementsAsideWithinTheCap()
        {
            int Cold(World world, Player player)
            {
                var slime = world.SpawnEnemy(Monsters.Shipped.Find("ice_slime"), player.Position + new Vec2(9, 0));
                player.Health = player.Stats.MaxHealth;
                return world.Hurt(player, slime, 60);
            }

            var plain = Room();
            var alone = With(plain, "bard", "copper_lute", "guard_song");
            Assert.AreEqual(0, alone.Stats.ResistFor(SkillTag.Cold));
            Assert.IsTrue(Use(plain, alone, "guard_song"));
            Run(plain, 0.5f);
            foreach (var element in World.ElementOrder) Assert.That(alone.Stats.ResistFor(element), Is.InRange(10, 12), "ten, a little more on the beat");

            var world = Room();
            var warden = With(world, "warden", "copper_staff", "raise_barrier");
            int open = Cold(world, warden);
            Assert.IsTrue(Use(world, warden, "raise_barrier", new Vec2(1.2f, 0)));
            Assert.AreEqual(open * (1 - World.WardResist / 100f), Cold(world, warden), 1f);

            var full = PlayerStats.From(new Equipment(), pet: new[] { new Modifier(StatType.Resistance, ModifierKind.Flat, 45, SkillTag.Cold) });
            Assert.AreEqual(0.5f, full.ResistShare(SkillTag.Cold, more: World.WardResist), 0.0001f, "the cap holds");
        }
    }
}
