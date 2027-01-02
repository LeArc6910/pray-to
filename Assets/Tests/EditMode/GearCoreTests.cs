using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // Cores in gear (cores.csv, GearCore, Combining, World.Combine.cs; Docs/CraftingCombos.md).
    public class GearCoreTests
    {
        static readonly LootData Data = Gear.Data;
        static readonly BossForge Forge = new BossForge(Data, Bosses.Shipped);
        static readonly Vec2 Right = new Vec2(1, 0), Up = new Vec2(0, 1);

        static GearCore Core(string id) => Data.CoreOf("core_" + id);
        static MaterialDefinition Material(string id) => Data.FindMaterial(id);
        static Item With(string baseId, string core) => Combining.With(Gear.Plain(baseId), Core(core), Data);

        static Equipment Wearing(params Item[] items)
        {
            var equipment = new Equipment();
            foreach (var item in items) equipment.Equip(item);
            return equipment;
        }

        static World Room(Player[] into, Equipment worn, int size = 40)
        {
            var world = new World(Maps.Room(size), TileMap.Center(size / 2, size / 2), Monsters.Shipped, 1, new WorldConfig { EnemyTarget = 0 }, Data, Tiles.Shipped) { Forge = Forge };
            into[0] = world.AddPlayer("a", worn);
            world.MonstersHold = true;
            return world;
        }

        static World Room(out Player player, params Item[] worn)
        {
            var into = new Player[1];
            var world = Room(into, Wearing(worn));
            player = into[0];
            return world;
        }

        static World Bench(out Player player, params Item[] worn)
        {
            var world = Room(out player, worn);
            world.Map[20, 21] = TileType.Workbench;
            return world;
        }

        static Enemy Put(World world, Player player, float x, float y = 0)
        {
            var enemy = world.SpawnEnemy(Monsters.Dummy, player.Position + new Vec2(x, y));
            enemy.Health = enemy.MaxHealth = 1_000_000_000;
            return enemy;
        }

        static void Run(World world, float seconds)
        {
            for (int i = 0; i < seconds * World.TicksPerSecond; i++) world.Step();
        }

        // What one blow takes, struck where no critical hit comes in.
        static float Dealt(World world, Player player, Enemy enemy, SkillTag tags = SkillTag.None)
        {
            float before = enemy.Health;
            world.Hurt(enemy, player, 10000000, tags);
            return before - enemy.Health;
        }

        static int Taken(World world, Player player, Enemy enemy, float damage = 20)
        {
            player.Health = Math.Max(player.Stats.MaxHealth, damage * 2);
            return world.Hurt(player, enemy, damage);
        }

        static void Pay(Inventory into, IEnumerable<(MaterialDefinition Material, int Count)> cost)
        {
            foreach (var (material, count) in cost) into.AddMaterial(material, count);
        }

        // ---- The sheet ----

        [Test]
        public void TheFirstFifteenCoresEachDoThreeThings()
        {
            CollectionAssert.IsEmpty(Data.Errors);
            Assert.AreEqual(15, Data.Cores.Count);
            CollectionAssert.AreEquivalent(new[] { "cave_warden", "antlion", "crystal_queen", "mad_general", "tide_serpent", "crown_wraith", "lava_titan" }, Data.Cores.Where(c => c.FromBoss).Select(c => c.From));
            CollectionAssert.AreEquivalent(Enum.GetValues(typeof(RiftAffix)).Cast<RiftAffix>().Where(a => a != RiftAffix.None), Data.Cores.Where(c => !c.FromBoss).Select(c => c.Elite), "one for each affix of an elite");
            foreach (var core in Data.Cores)
            {
                Assert.AreEqual(core.Name, Material(core.Id).Name);
                foreach (SlotCategory category in Enum.GetValues(typeof(SlotCategory)))
                    foreach (var effect in core.EffectsFor(category)) Assert.IsNotEmpty(effect.Describe(), core.Id);
                CollectionAssert.IsNotEmpty(core.Weapon);
                CollectionAssert.IsNotEmpty(core.Armor);
                CollectionAssert.IsNotEmpty(core.Trinket);
                if (core.FromBoss) Assert.IsTrue(core.Weapon.Single().IsTrait, core.Id);
            }
            var told = Data.Cores.SelectMany(c => new[] { c.Weapon, c.Armor, c.Trinket }.Select(e => e[0].Describe())).ToList();
            CollectionAssert.AllItemsAreUnique(told, "no two do the same");
        }

        // The user's rule (2027-01): a ward keeps its first numbers, all else is half.
        [Test]
        public void WardsKeepTheirSizesAndABossTraitIsWeakerThanItsWeapons()
        {
            Assert.AreEqual(12, Core("cave_warden").Trinket.Single().B);
            Assert.AreEqual(10, Core("tide_serpent").Armor.Single().A);
            Assert.AreEqual(6, Core("guard").Armor.Single().A);
            Assert.AreEqual(3, Core("guard").Weapon.Single().A);
            foreach (var core in Data.Cores.Where(c => c.FromBoss))
            {
                var weapon = Data.Bases.First(b => b.Trait != null && b.Legendary == core.From).Trait.Value;
                var trait = core.Weapon.Single();
                Assert.AreEqual(weapon.Kind, trait.Kind, core.Id);
                Assert.Less(trait.A, weapon.A, core.Id);
            }
        }

        [Test]
        public void ACoreGoesIntoLegendariesButNotHuntingSets()
        {
            foreach (var item in Data.Bases)
            {
                bool hunting = item.Set != null && !item.IsLegendary;
                Assert.AreEqual(!hunting && item.Tool.Length == 0, GearCore.Fits(item), item.Id);
            }
            var frames = Combining.Frames(Data);
            Assert.AreEqual(12, frames.Where(f => f.Item.Slot == ItemSlot.Weapon).Select(f => f.Item.Kind.Id).Distinct().Count(), "every kind of weapon");
            foreach (ItemSlot slot in new[] { ItemSlot.Helmet, ItemSlot.Chest, ItemSlot.Boots, ItemSlot.Ring, ItemSlot.Amulet })
                Assert.GreaterOrEqual(frames.Where(f => f.Item.Slot == slot).Select(f => DamageBands.BandOfLevel(f.Item.Level)).Distinct().Count(), 7, $"{slot} in every band");
            foreach (var frame in frames)
            {
                Assert.IsFalse(frame.Item.IsLegendary || frame.Item.IsHidden, frame.Id);
                var sample = Combining.Sample(frame, Core("cave_warden"));
                StringAssert.StartsWith("파수의 ", ItemText.Name(sample));
            }
        }

        [Test]
        public void ABadRowIsReported()
        {
            string text = File.ReadAllText(RepoFile.Find("Assets/_Project/Data/Loot/" + LootSheets.CoresFile));
            var lines = text.Split('\n');
            string Bad(string row) => lines[0] + "\n" + row + "\n";
            foreach (string row in new[]
            {
                "core_nothing,이름,앞말의,cave_warden,3,#E0A93C,trait_wave:15/5,still_guard:4,thorns:5",
                "core_cave_warden,수호자의 핵심,파수의,cave_warden,3,#E0A93C,no_such:1,still_guard:4,thorns:5",
            })
                CollectionAssert.IsNotEmpty(ShippedLoot.WithCores(Bad(row)).Errors, row);
        }

        // ---- Which of them work ----

        [Test]
        public void OneOfEachKindOfPieceWorksTheHigherFirst()
        {
            var helmet = With("iron_helmet", "swift");
            var chest = With("mithril_armor", "tough");
            var ring = With("iron_ring", "summon");
            var sword = With("iron_sword", "fierce");
            var worn = Wearing(helmet, chest, ring, sword);
            var states = GearCores.Of(worn, sword).ToDictionary(w => w.Item, w => w.State);
            Assert.AreEqual(CoreState.OtherPiece, states[helmet]);
            Assert.AreEqual(CoreState.On, states[chest]);
            Assert.AreEqual(CoreState.On, states[ring]);
            Assert.AreEqual(CoreState.On, states[sword]);
            Assert.AreEqual(CoreState.Spare, GearCores.Of(worn, null).Single(w => w.Item == sword).State);
            var effects = PlayerStats.From(worn).Effects;
            Assert.AreEqual(4, effects.ArmorMore);
            Assert.AreEqual(0, effects.MoveSpeed, "the helmet's is off");
            var lines = ItemText.Describe(helmet, worn: worn);
            Assert.IsTrue(lines.Any(l => l.Contains("날쌘 힘줄") && l.Contains("꺼짐")), string.Join("\n", lines));
            Assert.IsTrue(ItemText.Describe(chest, worn: worn).Any(l => l.Contains("굳은 껍데기") && l.Contains("켜짐")));
        }

        [Test]
        public void OnlyOneCoreThatGuardsWorksOnTheWholeBody()
        {
            var chest = With("iron_armor", "tide_serpent");
            var ring = With("iron_ring", "cave_warden");
            var states = GearCores.Of(Wearing(chest, ring), null).ToDictionary(w => w.Item, w => w.State);
            Assert.AreEqual(CoreState.On, states[chest]);
            Assert.AreEqual(CoreState.OtherGuard, states[ring]);
            var effects = PlayerStats.From(Wearing(chest, ring)).Effects;
            Assert.AreEqual(10, effects.WardShare);
            Assert.AreEqual(WardTrigger.Roll, effects.WardOn);
            // Every core that wards, heals or lessens blows says it guards.
            foreach (var core in Data.Cores)
                foreach (SlotCategory category in Enum.GetValues(typeof(SlotCategory)))
                {
                    var with = new GearEffects(core.EffectsFor(category));
                    bool guards = with.WardShare > 0 || with.KillHeal > 0 || with.StillGuard > 0 || with.NearGuard > 0 || with.LowGuard > 0 || with.HitGuard > 0;
                    if (guards) Assert.IsTrue(core.GuardsIn(category), $"{core.Id} {category}");
                }
        }

        [Test]
        public void TheBiggestWardOnlyAndItTakesTheBlowBeforeArmor()
        {
            var two = new GearEffects(Core("tide_serpent").Armor.Concat(Core("cave_warden").Trinket));
            Assert.AreEqual(12, two.WardShare, "the bigger, not both");
            Assert.AreEqual(WardTrigger.Hurt, two.WardOn);

            var world = Room(out var player, With("iron_armor", "tide_serpent"));
            var enemy = Put(world, player, 5);
            Assert.IsTrue(world.Roll(player.Id, Up));
            float ward = player.Ward;
            Assert.AreEqual(player.Stats.MaxHealth * 0.1f, ward, 0.01f);
            Run(world, 0.7f);
            float whole = ward / 2;
            player.Health = player.Stats.MaxHealth;
            world.Hurt(player, enemy, whole);
            Assert.AreEqual(ward - whole, player.Ward, 0.01f, "as struck, not as armor lessens it");
        }

        // ---- What each does ----

        [Test]
        public void StandingStillGuardsAndMovingDoesNot()
        {
            var world = Room(out var player, With("iron_armor", "cave_warden"));
            var enemy = Put(world, player, 3);
            Run(world, 1.2f);
            int still = Taken(world, player, enemy, 1000);
            Moves.Walk(world, player, player.Position + new Vec2(0, 1));
            world.Step();
            int moving = Taken(world, player, enemy, 1000);
            Assert.AreEqual(moving * 0.96f, still, 1.5f);
        }

        [Test]
        public void AHeavyBlowRaisesAWardAndALightOneDoesNot()
        {
            var world = Room(out var player, With("iron_ring", "cave_warden"));
            var enemy = Put(world, player, 3);
            player.Health = player.Stats.MaxHealth;
            world.Hurt(player, enemy, player.Stats.MaxHealth * 0.1f);
            Assert.AreEqual(0, player.Ward);
            world.Hurt(player, enemy, player.Stats.MaxHealth * 0.4f);
            Assert.AreEqual(player.Stats.MaxHealth * 0.12f, player.Ward, 0.01f);
        }

        [Test]
        public void ARollQuickensTheWalkAfterIt()
        {
            var world = Room(out var player, With("iron_armor", "antlion"));
            float walk = player.MoveSpeed;
            Assert.IsTrue(world.Roll(player.Id, Up));
            Run(world, World.RollTicks * World.TickSeconds + 0.1f);
            Assert.AreEqual(walk * 1.1f, player.MoveSpeed, 0.01f);
            Run(world, 2.2f);
            Assert.AreEqual(walk, player.MoveSpeed, 0.01f);
        }

        [Test]
        public void MonstersNearGuardAndStrengthen()
        {
            foreach (var (core, each, most) in new[] { ("mad_general", 1f, 5f), ("swarm", 0.75f, 3f) })
            {
                var world = Room(out var player, With("iron_armor", core));
                var enemy = Put(world, player, 2);
                world.Step();
                int one = Taken(world, player, enemy, 10000);
                for (int i = 0; i < 9; i++) Put(world, player, 2, 0.2f * (i - 4));
                Put(world, player, 9);
                world.Step();
                int many = Taken(world, player, enemy, 10000);
                Assert.AreEqual((100 - most) / (100 - each), many / (float)one, 0.005f, core);

                world = Room(out player, With("iron_ring", core));
                enemy = Put(world, player, 2);
                world.Step();
                float alone = Dealt(world, player, enemy);
                for (int i = 0; i < 9; i++) Put(world, player, 2, 0.2f * (i - 4));
                world.Step();
                Assert.AreEqual((100 + most) / (100 + each), Dealt(world, player, enemy) / alone, 0.005f, core);
            }
        }

        [Test]
        public void HealthManaAndTheFightChangeWhatIsDealt()
        {
            float Ratio(string core, Action<World, Player, Enemy> ready, SkillTag tags = SkillTag.None)
            {
                float Of(bool with)
                {
                    var world = Room(out var player, with ? With("iron_ring", core) : Gear.Plain("iron_ring"));
                    var enemy = Put(world, player, 2);
                    world.Step();
                    ready(world, player, enemy);
                    return Dealt(world, player, enemy, tags);
                }
                return Of(true) / Of(false);
            }

            void Nothing(World w, Player p, Enemy e) => e.Health--;
            Assert.AreEqual(1.03f, Ratio("tide_serpent", Nothing), 0.002f, "mana is full");
            Assert.AreEqual(1, Ratio("tide_serpent", (w, p, e) => { e.Health--; p.Mana = p.Stats.MaxMana * 0.4f; }), 0.002f);
            Assert.AreEqual(1.06f, Ratio("lava_titan", (w, p, e) => { e.Health--; p.Health = p.Stats.MaxHealth * 0.45f; }), 0.002f);
            Assert.AreEqual(1, Ratio("lava_titan", Nothing), 0.002f);
            Assert.AreEqual(1.175f, Ratio("antlion", (w, p, e) => { }), 0.002f, "a target at full health");
            Assert.AreEqual(1, Ratio("antlion", (w, p, e) => e.Health *= 0.9f), 0.002f);
            Assert.AreEqual(1.03f, Ratio("frost", (w, p, e) => { e.Health--; e.Afflictions.ChillTicks = 50; }), 0.002f);
            Assert.AreEqual(1.025f, Ratio("summon", Nothing, SkillTag.Summon), 0.002f);
            Assert.AreEqual(1, Ratio("summon", Nothing), 0.002f, "only what summons deal");
            Assert.AreEqual(1.04f, Ratio("swift", (w, p, e) => { e.Health--; w.Roll(p.Id, Up); Run(w, 0.8f); }), 0.002f);
            Assert.AreEqual(1.04f, Ratio("guard", (w, p, e) => { e.Health--; p.SwapWard = 10; p.SwapWardTicks = 50; }), 0.002f);
        }

        [Test]
        public void ALongFightStrengthensUpToItsMostAndARestEndsIt()
        {
            var world = Room(out var player, With("iron_ring", "fire"));
            var enemy = Put(world, player, 2);
            Run(world, 20);
            float first = Dealt(world, player, enemy);
            for (int i = 0; i < 8; i++)
            {
                Run(world, 3);
                Dealt(world, player, enemy);
            }
            Assert.AreEqual(1.01f, Dealt(world, player, enemy) / first, 0.002f, "two tens of seconds");
            for (int i = 0; i < 25; i++)
            {
                Run(world, 3);
                Dealt(world, player, enemy);
            }
            Assert.AreEqual(1.03f, Dealt(world, player, enemy) / first, 0.002f);
            Run(world, 6);
            Assert.AreEqual(1, Dealt(world, player, enemy) / first, 0.002f, "the fight was over");
        }

        [Test]
        public void StatsOfACoreAreInTheSheetOfStats()
        {
            PlayerStats Of(string baseId, string core) => PlayerStats.From(Wearing(core == null ? Gear.Plain(baseId) : With(baseId, core)));
            Assert.AreEqual(Of("iron_sword", null).AttacksPerSecond * 1.025f, Of("iron_sword", "swift").AttacksPerSecond, 0.001f);
            Assert.AreEqual(Of("iron_armor", null).MoveSpeed * 1.025f, Of("iron_armor", "swift").MoveSpeed, 0.001f);
            Assert.AreEqual(Of("iron_armor", null).Armor * 1.04f, Of("iron_armor", "tough").Armor, 0.01f);
            Assert.AreEqual(Of("iron_ring", null).MaxHealth * 1.03f, Of("iron_ring", "tough").MaxHealth, 0.01f);
            Assert.Greater(Of("iron_sword", "fierce").CritDamage, Of("iron_sword", null).CritDamage);
        }

        [Test]
        public void HitsGuardFrostAndWard()
        {
            var world = Room(out var player, With("iron_sword", "tough"));
            var enemy = Put(world, player, 1);
            int before = Taken(world, player, enemy, 10000);
            Strike(world, player, 12, enemy);
            Assert.AreEqual(0.975f, Taken(world, player, enemy, 10000) / (float)before, 0.003f, "five hits' worth at most");

            world = Room(out player, With("iron_sword", "frost"));
            enemy = Put(world, player, 1);
            Strike(world, player, 3, enemy);
            Assert.IsFalse(enemy.Afflictions.Chilled);
            Strike(world, player, 1, enemy);
            Assert.IsTrue(enemy.Afflictions.Chilled, "the fourth hit slows");

            world = Room(out player, With("iron_sword", "guard"));
            enemy = Put(world, player, 1);
            Strike(world, player, 9, enemy);
            Assert.AreEqual(0, player.Ward);
            Strike(world, player, 1, enemy);
            Assert.AreEqual(player.Stats.MaxHealth * 0.03f, player.Ward, 0.01f);
        }

        // Basic attacks until so many have landed on it.
        static List<SimEvent> Strike(World world, Player player, int hits, Enemy on)
        {
            var events = new List<SimEvent>();
            world.TakeEvents();
            var place = on.Position;
            world.SetAttacking(player.Id, true);
            for (int i = 0; i < 2000 && hits > 0; i++)
            {
                player.Facing = Right;
                world.Step();
                on.Position = place;
                var now = world.TakeEvents();
                events.AddRange(now);
                hits -= now.Count(e => e.Type == SimEventType.Hit && e.Cause == 0 && e.Target == on.Id);
            }
            world.SetAttacking(player.Id, false);
            Assert.LessOrEqual(hits, 0, "it struck");
            return events;
        }

        [Test]
        public void TheWeaponCoresTraitsComeOut()
        {
            foreach (var core in Data.Cores.Where(c => c.Weapon.Single().IsTrait))
            {
                var world = Room(out var player, Combining.With(Gear.Plain("iron_sword"), core, Data));
                var enemy = Put(world, player, 1);
                var beside = Put(world, player, 1.2f, 1.6f);
                var events = Strike(world, player, 16, enemy);
                for (int i = 0; i < World.Ticks(2); i++)
                {
                    world.Step();
                    events.AddRange(world.TakeEvents());
                }
                var kind = core.Weapon.Single().Kind;
                Assert.IsTrue(events.Any(e => e.Type == SimEventType.Trait && World.TraitKindOf(e.Amount) == kind), core.Id);
                // Frost only slows; what the wraith's soul strikes is another.
                if (kind != GearEffectKind.TraitFrost) Assert.IsTrue(events.Any(e => e.Type == SimEventType.Hit && e.Cause == World.TraitCause), core.Id + " strikes");
                Assert.IsNotNull(beside);
            }
        }

        [Test]
        public void ABossWeaponKeepsItsOwnTraitBesideTheCores()
        {
            var weapon = Data.Bases.First(b => b.Trait is GearEffect own && own.Kind == GearEffectKind.TraitSandpit && b.Legendary != null);
            var world = Room(out var player, Combining.With(Gear.Plain(weapon.Id), Core("cave_warden"), Data));
            var enemy = Put(world, player, 1);
            var kinds = Strike(world, player, 12, enemy).Where(e => e.Type == SimEventType.Trait).Select(e => World.TraitKindOf(e.Amount)).Distinct().ToList();
            CollectionAssert.AreEquivalent(new[] { weapon.Trait.Value.Kind, GearEffectKind.TraitWave }, kinds);
        }

        [Test]
        public void ARollLeavesBurningGround()
        {
            var world = Room(out var player, With("iron_sword", "swift"), With("iron_armor", "fire"));
            var enemy = Put(world, player, 0.5f);
            enemy.Health = 1000;
            Assert.IsTrue(world.Roll(player.Id, Up));
            float before = enemy.Health;
            Run(world, 3.5f);
            Assert.Less(enemy.Health, before);
            float after = enemy.Health;
            Run(world, 2);
            Assert.AreEqual(after, enemy.Health, "it goes out");
        }

        [Test]
        public void AStrikerIsSlowedAndAPotionHealsMore()
        {
            var world = Room(out var player, With("iron_armor", "frost"));
            var enemy = Put(world, player, 2);
            Taken(world, player, enemy, 20);
            Assert.IsTrue(enemy.Afflictions.Chilled);

            float Healed(string core)
            {
                var w = Room(out var p, core == null ? Gear.Plain("iron_armor") : With("iron_armor", core));
                var potion = Data.Consumables.First(c => !c.IsFood && c.Heal > 0);
                p.Inventory.AddConsumable(potion);
                p.Health = 1;
                Assert.IsTrue(w.UseConsumable(p.Id, potion));
                Run(w, 0.1f);
                return p.Health - 1;
            }
            Assert.AreEqual(1.125f, Healed("crown_wraith") / Healed(null), 0.02f);
        }

        // A kill counts however it was done: by hand, by a skill or by what one summoned.
        [Test]
        public void KillsHealAndGiveManaWhoeverStruckForTheWearer()
        {
            foreach (var tags in new[] { SkillTag.None, SkillTag.Summon, SkillTag.Magic })
            {
                var world = Room(out var player, With("iron_ring", "crown_wraith"));
                player.Health = 10;
                var enemy = world.SpawnEnemy(Monsters.Dummy, player.Position + new Vec2(1, 0));
                world.Hurt(enemy, player, 1e9f, tags);
                Assert.IsTrue(enemy.IsDead);
                Assert.AreEqual(10 + player.Stats.MaxHealth * 0.015f, player.Health, 0.01f, tags.ToString());

                world = Room(out player, With("iron_ring", "crystal_queen"));
                player.Mana = 1;
                enemy = world.SpawnEnemy(Monsters.Dummy, player.Position + new Vec2(1, 0));
                world.Hurt(enemy, player, 1e9f, tags);
                Assert.AreEqual(3.5f, player.Mana, 0.01f, tags.ToString());
            }
        }

        // ---- Where they come from ----

        static int Cores(World world, string id) => world.GroundLoot.Where(l => l.Material?.Id == id).Sum(l => l.Count);

        [Test]
        public void ABossLeavesItsCoreForCertainTheFirstTimeThenOneInFour()
        {
            int Left(int felled)
            {
                int cores = 0;
                for (int i = 0; i < 400; i++)
                {
                    var world = new World(Maps.Room(20), TileMap.Center(10, 10), Monsters.Shipped, (ulong)(i + 1), new WorldConfig { EnemyTarget = 0 }, Data) { Forge = Forge };
                    var player = world.AddPlayer("a", null);
                    for (int k = 0; k < felled; k++) world.ForceRecord(player, RecordKind.Boss, "cave_warden");
                    var boss = world.PlaceBoss(Bosses.Shipped.Find("cave_warden"), player.Position + new Vec2(2, 0), 8);
                    world.Wake(boss);
                    world.DropFrom(boss);
                    cores += Cores(world, "core_cave_warden");
                }
                return cores;
            }
            Assert.AreEqual(400, Left(1));
            Assert.That(Left(2), Is.InRange(75, 125));
        }

        [Test]
        public void ElitesLeaveTheirAffixesCoresAndMarks()
        {
            var kind = Monsters.Shipped.Find("slime");
            int cores = 0, marks = 0, other = 0;
            for (int i = 0; i < 400; i++)
            {
                var world = new World(Maps.Room(20), TileMap.Center(10, 10), Monsters.Shipped, (ulong)(i + 1), new WorldConfig { EnemyTarget = 0 }, Data);
                var player = world.AddPlayer("a", null);
                var elite = world.MakeEliteHere(kind, player.Position + new Vec2(2, 0), EliteRank.Leader, RiftAffix.Fierce);
                world.Hurt(elite, player, 1e9f);
                cores += Cores(world, "core_fierce");
                other += Data.Cores.Where(c => c.Id != "core_fierce").Sum(c => Cores(world, c.Id));
                marks += Cores(world, Combining.Mark);
            }
            Assert.That(cores, Is.InRange(22, 62), "one leader in ten");
            Assert.AreEqual(0, other);
            Assert.AreEqual(400, marks, "a mark each");

            var plain = new World(Maps.Room(20), TileMap.Center(10, 10), Monsters.Shipped, 1, new WorldConfig { EnemyTarget = 0 }, Data);
            var hunter = plain.AddPlayer("a", null);
            for (int i = 0; i < 50; i++) plain.Hurt(plain.SpawnEnemy(kind, hunter.Position + new Vec2(2, 0)), hunter, 1e9f);
            Assert.AreEqual(0, Cores(plain, Combining.Mark), "a common monster has none");
        }

        // ---- At the workbench ----

        [Test]
        public void APieceIsMadeWithTheCoreInIt()
        {
            var frame = Combining.Frames(Data).First(f => f.Item.Id == "iron_sword");
            var core = Core("cave_warden");
            var cost = Combining.CostOf(frame, core, Data);
            foreach (var (material, count) in frame.Ingredients) Assert.GreaterOrEqual(cost.Single(c => c.Material == material).Count, count);
            Assert.AreEqual(1, cost.Single(c => c.Material.Id == core.Id).Count);
            Assert.AreEqual(Combining.EssencePerBand * DamageBands.BandOfLevel(frame.Item.Level), cost.Single(c => c.Material.Id == World.Essence).Count);

            var world = Bench(out var player);
            Assert.IsFalse(world.Combine(player.Id, frame, core), "nothing to pay with");
            Pay(player.Inventory, cost);
            Assert.IsTrue(world.Combine(player.Id, frame, core));
            var made = player.Inventory.Items.Single();
            Assert.AreSame(core, made.Core);
            Assert.AreEqual(Rarity.Rare, made.Rarity);
            Assert.Greater(made.Affixes.Count, 0);
            Assert.AreNotEqual(0, made.Id);
            var damage = frame.Item.Implicits.First(r => r.Stat == StatType.Damage && r.Kind == ModifierKind.Flat);
            Assert.That(made.Implicits.First(m => m.Stat == StatType.Damage && m.Kind == ModifierKind.Flat).Value,
                Is.InRange((int)MathF.Round(damage.Min * 1.15f), (int)MathF.Round(damage.Max * 1.15f)));
            foreach (var (material, _) in cost) Assert.AreEqual(0, player.Inventory.CountOf(material), material.Id);
        }

        [Test]
        public void EveryFrameTakesEveryCore()
        {
            foreach (var frame in Combining.Frames(Data))
            {
                var world = Bench(out var player);
                world.Map[19, 21] = frame.Station ?? TileType.Workbench;
                var core = Data.Cores[frame.Id.Length % Data.Cores.Count];
                Pay(player.Inventory, Combining.CostOf(frame, core, Data));
                Assert.IsTrue(world.Combine(player.Id, frame, core), frame.Id);
            }
        }

        [Test]
        public void ACoreIsPutIntoWornGearAndTheOldOneIsGone()
        {
            var chest = Gear.Plain("iron_armor");
            var world = Bench(out var player, chest);
            chest = player.Equipment[ItemSlot.Chest];
            var swift = Core("swift");
            var tough = Core("tough");
            Assert.IsFalse(world.PutCore(player.Id, chest.Id, swift));
            Pay(player.Inventory, Combining.CostOf(chest, swift, Data));
            float walk = player.Stats.MoveSpeed;
            Assert.IsTrue(world.PutCore(player.Id, chest.Id, swift));
            Assert.AreEqual(walk * 1.025f, player.Stats.MoveSpeed, 0.001f, "at once");
            Pay(player.Inventory, Combining.CostOf(chest, swift, Data));
            Assert.IsFalse(world.PutCore(player.Id, chest.Id, swift), "it is in already");
            player.Inventory.AddMaterial(Material(tough.Id));
            Assert.IsTrue(world.PutCore(player.Id, chest.Id, tough));
            Assert.AreSame(tough, chest.Core);
            Assert.AreEqual(1, player.Inventory.CountOf(Material(swift.Id)), "the one never spent; the one inside is gone");

            var legendary = Data.Bases.First(b => b.Legendary == "cave_warden" && b.Slot == ItemSlot.Helmet);
            world.Give(player, Gear.Plain(legendary.Id, 0, Rarity.Legendary));
            var helmet = player.Inventory.Items.Single(i => i.Base == legendary);
            Pay(player.Inventory, Combining.CostOf(helmet, swift, Data));
            Assert.IsTrue(world.PutCore(player.Id, helmet.Id, swift), "a legendary too");
            var hunting = Data.Bases.First(b => b.Set != null && !b.IsLegendary);
            world.Give(player, Gear.Plain(hunting.Id));
            var hunted = player.Inventory.Items.Single(i => i.Base == hunting);
            Pay(player.Inventory, Combining.CostOf(hunted, swift, Data));
            Assert.IsFalse(world.PutCore(player.Id, hunted.Id, swift), "not a hunting set");
        }

        [Test]
        public void WhatIsInAChestNearPaysTooAndNothingIsDoneAwayFromABench()
        {
            var world = Bench(out var player, Gear.Plain("iron_armor"));
            var chest = player.Equipment[ItemSlot.Chest];
            var core = Core("swift");
            world.Build(21, 20, TileType.Chest);
            Pay(world.ChestAt(21, 20), Combining.CostOf(chest, core, Data));
            Assert.IsTrue(world.PutCore(player.Id, chest.Id, core));

            var far = Room(out var other, Gear.Plain("iron_armor"));
            Pay(other.Inventory, Combining.CostOf(other.Equipment[ItemSlot.Chest], core, Data));
            Assert.IsFalse(far.PutCore(other.Id, other.Equipment[ItemSlot.Chest].Id, core));
        }

        [Test]
        public void SixFightsOrTwelveMarksAreTradedForACore()
        {
            foreach (var core in Data.Cores)
            {
                var world = Bench(out var player);
                var cost = Combining.TradeFor(core, Forge, Data);
                CollectionAssert.IsNotEmpty(cost, core.Id);
                if (core.FromBoss)
                    foreach (var (material, count) in Forge.TrophiesOf(core.From)) Assert.AreEqual(6 * count, cost.Single(c => c.Material == material).Count);
                else Assert.AreEqual((Material(Combining.Mark), 12), cost.Single());
                Assert.IsFalse(world.TradeCore(player.Id, core));
                Pay(player.Inventory, cost);
                Assert.IsTrue(world.TradeCore(player.Id, core));
                Assert.AreEqual(1, player.Inventory.CountOf(Material(core.Id)));
                foreach (var (material, _) in cost) Assert.AreEqual(0, player.Inventory.CountOf(material));
            }
        }

        // ---- Kept and sent ----

        [Test]
        public void ACoreIsSavedAndSent()
        {
            var sword = With("iron_sword", "lava_titan");
            sword.Enchant = SkillTag.Fire;
            var bag = new Inventory();
            bag.TryAdd(With("iron_ring", "summon"));
            bag.AddMaterial(Material("core_guard"), 2);
            var read = CharacterSave.Read(CharacterSave.Write(Wearing(sword), bag), Data);
            Assert.AreSame(Core("lava_titan"), read.Equipment[ItemSlot.Weapon].Core);
            Assert.AreEqual(SkillTag.Fire, read.Equipment[ItemSlot.Weapon].Enchant);
            Assert.AreSame(Core("summon"), read.Bag.Items.Single().Core);

            using var stream = new MemoryStream();
            using (var w = new BinaryWriter(stream, System.Text.Encoding.UTF8, leaveOpen: true)) ItemCodec.Write(w, sword, Data);
            stream.Position = 0;
            Assert.AreSame(Core("lava_titan"), ItemCodec.Read(new BinaryReader(stream), Data).Core);
        }

        [Test]
        public void AClientCombinesThroughTheHost()
        {
            var session = new NetTests.Session();
            var client = session.Join(1, "앨리스");
            var host = session.Host;
            var player = host.World.Players[0];
            int x = (int)player.Position.X, y = (int)player.Position.Y;
            host.World.Map[x, y + 1] = TileType.Workbench;
            var frame = Combining.Frames(Data).Last(f => f.Station == TileType.Workbench || f.Station == null);
            var core = Data.Cores.Last();
            player.Inventory.AddMaterial(Material(Combining.Mark), 12);
            Pay(player.Inventory, Combining.CostOf(frame, core, Data));
            player.Inventory.AddMaterial(Material("core_swift"));
            foreach (var (material, count) in frame.Ingredients) player.Inventory.AddMaterial(material, count);
            player.Inventory.AddMaterial(Material(World.Essence), 40);
            foreach (string bar in DamageBands.TierNames) player.Inventory.AddMaterial(Material(bar + "_bar"));
            player.InventoryVersion++;
            session.Send(1, client.CombineCommand(frame, core));
            session.Tick(3);
            var made = client.Bag.Items.Single(i => i?.Core != null);
            Assert.AreEqual(core, made.Core);
            session.Send(1, client.PutCoreCommand(made, Core("swift")));
            session.Tick(3);
            Assert.AreEqual(Core("swift"), client.Bag.Items.Single(i => i?.Core != null).Core);
            session.Send(1, client.TradeCoreCommand(Core("guard")));
            session.Tick(3);
            Assert.AreEqual(1, client.Bag.CountOf(Material("core_guard")));
        }

        [Test]
        public void TheGuideAsksForOneCore()
        {
            var goal = Guide.Shipped.Goals.Single(g => g.Id == "core");
            var world = Bench(out var player);
            Assert.IsFalse(GuideProgress.IsMet(goal.Conditions.Single(), GuideFacts.Of(world, player)));
            world.Give(player, With("iron_sword", "swift"));
            Assert.IsTrue(GuideProgress.IsMet(goal.Conditions.Single(), GuideFacts.Of(world, player)));
        }
    }
}
