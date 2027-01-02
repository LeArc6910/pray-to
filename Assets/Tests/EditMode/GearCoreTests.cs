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
        public void TheThirtyCoresEachDoThreeThings()
        {
            CollectionAssert.IsEmpty(Data.Errors);
            Assert.AreEqual(30, Data.Cores.Count);
            CollectionAssert.AreEquivalent(Bosses.Shipped.Bosses.Where(b => b.HasTrophy || Data.Bases.Any(i => i.Legendary == b.Id)).Select(b => b.Id), Data.Cores.Where(c => c.FromBoss).Select(c => c.From), "one for each boss, both of a pair");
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
            Assert.AreEqual(15, Core("royal_colossus").Armor.Single().B);
            Assert.AreEqual(20, Core("void_devourer").Armor.Single().A);
            // The pair's weapons all strike with the twin shadow; the lone one is the ember keeper's core's alone.
            foreach (var core in Data.Cores.Where(c => c.FromBoss && c.From != "gate_twins_ember"))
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
                    bool guards = with.WardShare > 0 || with.KillHeal > 0 || with.StillGuard > 0 || with.NearGuard > 0 || with.LowGuard > 0 || with.HitGuard > 0
                        || with.AgainGuard > 0 || with.NextGuard > 0 || with.AllyGuard > 0 || with.AloneGuard > 0 || with.NearTake > 0 || with.NearHeal > 0 || with.LostHeal > 0
                        || with.LastStand > 0 || with.HealMore > 0;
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
                var kind = core.Weapon.Single().Kind;
                var home = player.Position;
                if (kind == GearEffectKind.TraitIai) (enemy.State, enemy.StateTicks) = (EnemyState.Windup, 10000);
                if (kind == GearEffectKind.TraitGrudge) Taken(world, player, enemy);
                if (kind == GearEffectKind.TraitDawn)
                    for (int i = 0; i < 24; i++)
                    {
                        Assert.IsTrue(world.MovePlayer(player.Id, player.Position + new Vec2(0, i < 12 ? -0.2f : 0.2f), player.Facing, 1));
                        world.Step();
                    }
                if (kind == GearEffectKind.TraitHeads)
                {
                    Assert.IsTrue(world.Roll(player.Id, Up));
                    Run(world, 0.7f);
                }
                if (Vec2.Distance(player.Position, home) > 0.01f) Moves.Walk(world, player, home);
                world.Step();
                // An afterimage waits for a critical hit.
                var events = Strike(world, player, kind == GearEffectKind.TraitEcho ? 80 : 16, enemy);
                for (int i = 0; i < World.Ticks(3.2f); i++)
                {
                    world.Step();
                    events.AddRange(world.TakeEvents());
                }
                Assert.IsTrue(events.Any(e => e.Type == SimEventType.Trait && World.TraitKindOf(e.Amount) == kind), core.Id);
                // Frost only slows, and gnawing makes the blows themselves harder.
                if (kind != GearEffectKind.TraitFrost && kind != GearEffectKind.TraitGnaw) Assert.IsTrue(events.Any(e => e.Type == SimEventType.Hit && e.Cause == World.TraitCause), core.Id + " strikes");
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

        // ---- The later bosses' ----

        static float More(string core, Action<World, Player, Enemy> ready, SkillTag tags = SkillTag.None)
        {
            float With(Item ring)
            {
                var world = Room(out var player, ring);
                var enemy = Put(world, player, 2);
                Run(world, 0.2f);
                ready(world, player, enemy);
                return Dealt(world, player, enemy, tags);
            }
            return With(GearCoreTests.With("iron_ring", core)) / With(Gear.Plain("iron_ring"));
        }

        [Test]
        public void TheStateOfTheStruckAndTheWearerChangeWhatIsDealt()
        {
            void Is(float more, string core, Action<World, Player, Enemy> ready, string why) => Assert.AreEqual(1 + more / 100, More(core, ready), 0.003f, core + ": " + why);
            Is(0, "shrine_samurai", (w, p, e) => { }, "at rest");
            Is(5, "shrine_samurai", (w, p, e) => e.State = EnemyState.Windup, "winding up");
            Is(0, "silk_mother", (w, p, e) => { }, "free");
            Is(5, "silk_mother", (w, p, e) => e.Afflictions.ChillTicks = 30, "slowed");
            Is(0, "old_demon_king", (w, p, e) => e.Health = e.MaxHealth * 0.31f, "over 30%");
            Is(6, "old_demon_king", (w, p, e) => e.Health = e.MaxHealth * 0.29f, "under 30%");
            Is(4, "hero_kyle", (w, p, e) => p.Health = p.Stats.MaxHealth, "whole");
            Is(0, "hero_kyle", (w, p, e) => p.Health = p.Stats.MaxHealth * 0.79f, "hurt");
            Is(5, "fallen_apostle", (w, p, e) => Run(w, 5.1f), "calm");
            Is(0, "fallen_apostle", (w, p, e) => { Run(w, 5.1f); Taken(w, p, e, 5); }, "just struck");
            Is(0, "gate_twins", (w, p, e) => { }, "alone");
            Is(3, "gate_twins_ember", (w, p, e) => { }, "alone");
            Is(3, "gate_twins", (w, p, e) => w.AddPlayer("b", null), "a fellow near");
            Is(0, "gate_twins_ember", (w, p, e) => w.AddPlayer("b", null), "a fellow near");
            Is(0, "void_lord", (w, p, e) => { }, "no ward");
            Is(6, "void_lord", (w, p, e) => { p.Ward = 10; p.WardTicks = 100; }, "a ward");
        }

        [Test]
        public void AFallenGuardAndALivedThroughUltimateAreTimesToStrike()
        {
            float Boss(Item ring, Action<World, Player, Boss> ready)
            {
                var world = Room(out var player, ring);
                var boss = world.PlaceBoss(Bosses.Shipped.Find("royal_colossus"), player.Position + new Vec2(5, 0), 8);
                world.WakeNow(boss);
                world.JoinFight(boss, player);
                ready(world, player, boss);
                float before = boss.Health;
                world.Hurt(boss, player, 10000);
                return before - boss.Health;
            }
            void Is(float more, string core, Action<World, Player, Boss> ready) =>
                Assert.AreEqual(1 + more / 100, Boss(With("iron_ring", core), ready) / Boss(Gear.Plain("iron_ring"), ready), 0.003f, core);
            Is(0, "royal_colossus", (w, p, b) => { });
            Is(10, "royal_colossus", (w, p, b) => b.State = BossState.Groggy);

            float Armor(string armor, bool ultimate)
            {
                return Boss(armor == null ? Gear.Plain("iron_armor") : With("iron_armor", armor), (w, p, b) =>
                {
                    int attack = b.Definition.Attacks.ToList().FindIndex(a => DamageBands.KindOf(a) == HitKind.Ultimate == ultimate) + 1;
                    Assert.Greater(attack, 0);
                    p.Health = p.Stats.MaxHealth;
                    w.Hurt(p, b, attack, 5);
                });
            }
            Assert.AreEqual(1.075f, Armor("red_dragon", true) / Armor(null, true), 0.003f);
            Assert.AreEqual(1, Armor("red_dragon", false) / Armor(null, false), 0.003f);
            Assert.AreEqual(1.04f, Armor("black_knight", false) / Armor(null, false), 0.003f, "struck in any way");
        }

        [Test]
        public void BlowsAreLessenedByWhatIsAroundAndBefore()
        {
            float Less(string core, Action<World, Player, Enemy> ready)
            {
                float With(Item armor)
                {
                    var world = Room(out var player, armor);
                    var enemy = Put(world, player, 2);
                    Run(world, 0.2f);
                    ready(world, player, enemy);
                    return Taken(world, player, enemy, 20000);
                }
                return 100 - 100 * With(GearCoreTests.With("iron_armor", core)) / With(Gear.Plain("iron_armor"));
            }
            void Is(float less, string core, Action<World, Player, Enemy> ready) => Assert.AreEqual(less, Less(core, ready), 0.1f, core);
            void Struck(World w, Player p, Enemy e, int times)
            {
                for (int i = 0; i < times; i++)
                {
                    Taken(w, p, e, 20000);
                    Run(w, 1);
                }
            }
            Is(0, "vein_eater", (w, p, e) => { });
            Is(2, "vein_eater", (w, p, e) => Struck(w, p, e, 1));
            Is(6, "vein_eater", (w, p, e) => Struck(w, p, e, 5));
            Is(0, "vein_eater", (w, p, e) => { Struck(w, p, e, 5); Run(w, 5); });
            Is(25, "void_lord", (w, p, e) => { });
            Is(0, "void_lord", (w, p, e) => Struck(w, p, e, 1));
            Is(25, "void_lord", (w, p, e) => { Struck(w, p, e, 1); Run(w, 19.1f); });
            Is(3, "gate_twins_ember", (w, p, e) => { });
            Is(0, "gate_twins", (w, p, e) => { });
            Is(3, "gate_twins", (w, p, e) => w.AddPlayer("b", null));
            Is(0, "gate_twins_ember", (w, p, e) => w.AddPlayer("b", null));
            Is(2.5f, "old_demon_king", (w, p, e) => { });
            Is(0, "old_demon_king", (w, p, e) => e.Position = p.Position + new Vec2(9, 0));
        }

        // The user's rule (2027-01): a blow that leaves nothing comes back at 1, once a boss fight.
        [Test]
        public void KylesCrestHoldsAtOneOnceInABossFight()
        {
            var world = Room(out var player, With("iron_armor", "hero_kyle"));
            var enemy = Put(world, player, 3);
            var boss = world.PlaceBoss(Bosses.With("dummy,hit,치기,,circle,self,1,10,1,0,0,0,1,0,0,1,1,\n", health: 100000), player.Position + new Vec2(5, 0), 8);
            world.WakeNow(boss);
            world.JoinFight(boss, player);
            world.Hurt(player, boss, 1, 1e6f);
            Assert.AreEqual(1, player.Health);
            Assert.IsFalse(player.IsDead);
            Assert.IsTrue(player.Guarded, "a flurry's next blow comes to nothing");
            Run(world, 0.6f);
            Assert.IsFalse(player.Guarded);
            world.Hurt(player, boss, 1, 1e6f);
            Assert.IsTrue(player.IsDead, "not twice in a fight");

            world = Room(out player, With("iron_armor", "hero_kyle"));
            enemy = Put(world, player, 3);
            world.Hurt(player, enemy, 1e6f);
            Assert.IsTrue(player.IsDead, "only in a boss fight");
        }

        [Test]
        public void HealthComesBackInACrowdAndForWhatIsLost()
        {
            float Back(Item armor, int near, float seconds)
            {
                var world = Room(out var player, armor);
                for (int i = 0; i < near; i++) Put(world, player, 1.5f, i - 1);
                world.Step();
                player.Health = player.Stats.MaxHealth / 2;
                Run(world, seconds);
                return (player.Health - player.Stats.MaxHealth / 2) / player.Stats.MaxHealth * 100;
            }
            float plain = Back(Gear.Plain("iron_armor"), 3, 6);
            Assert.AreEqual(1.8f, Back(With("iron_armor", "plague_marshal"), 3, 6) - plain, 0.1f);
            Assert.AreEqual(0, Back(With("iron_armor", "plague_marshal"), 2, 6) - plain, 0.05f);
            Assert.AreEqual(1, Back(With("iron_armor", "black_hydra"), 0, 6) - plain, 0.1f, "1% of the lost half, twice");
        }

        [Test]
        public void HealsAreMoreAndAHeavyBlowWardsColossusArmor()
        {
            float Healed(Item ring)
            {
                var world = Room(out var player, ring);
                var potion = Data.Consumables.First(c => !c.IsFood && c.Heal > 0);
                player.Inventory.AddConsumable(potion);
                player.Health = 1;
                Assert.IsTrue(world.UseConsumable(player.Id, potion));
                Run(world, 0.1f);
                return player.Health - 1;
            }
            Assert.AreEqual(1.06f, Healed(With("iron_ring", "black_knight")) / Healed(Gear.Plain("iron_ring")), 0.02f);

            var room = Room(out var wearer, With("iron_armor", "royal_colossus"));
            var enemy = Put(room, wearer, 3);
            wearer.Health = 100000;
            room.Hurt(wearer, enemy, wearer.Stats.MaxHealth * 0.2f);
            Assert.AreEqual(0, wearer.Ward, "not a light one");
            room.Hurt(wearer, enemy, wearer.Stats.MaxHealth * 3);
            Assert.AreEqual(wearer.Stats.MaxHealth * 0.15f, wearer.Ward, 0.01f);
        }

        [Test]
        public void ASignQuickensTheStepAndARollLeavesThreads()
        {
            var world = Room(out var player, With("iron_armor", "shrine_samurai"));
            var enemy = Put(world, player, 4);
            world.Step();
            float walk = player.MoveSpeed;
            enemy.State = EnemyState.Windup;
            world.Step();
            Assert.AreEqual(walk * 1.06f, player.MoveSpeed, 0.01f);
            enemy.Position = player.Position + new Vec2(12, 0);
            world.Step();
            Assert.AreEqual(walk, player.MoveSpeed, 0.01f, "too far away");

            world = Room(out player, With("iron_armor", "silk_mother"));
            enemy = Put(world, player, 0.8f);
            Assert.IsTrue(world.Roll(player.Id, Up));
            Run(world, 0.5f);
            Assert.IsTrue(enemy.Afflictions.Chilled);
            Assert.AreEqual(enemy.MaxHealth, enemy.Health, "threads do not hurt");
            Run(world, 4.5f);
            Assert.IsFalse(enemy.Afflictions.Chilled, "they are gone");
        }

        [Test]
        public void RollsComeBackSooner()
        {
            int Wait(Item armor)
            {
                var world = Room(out var player, armor);
                Assert.IsTrue(world.Roll(player.Id, Up));
                int left = player.RollCharges.Ready;
                int ticks = 0;
                while (player.RollCharges.Ready == left && ticks++ < 1000) world.Step();
                return ticks;
            }
            Assert.AreEqual(1 / 1.06f, Wait(With("iron_armor", "fallen_apostle")) / (float)Wait(Gear.Plain("iron_armor")), 0.02f);
        }

        // ---- With skills ----

        static World Caster(out Player player, out Enemy enemy, params Item[] worn)
        {
            var world = new World(Maps.Room(40), TileMap.Center(20, 20), Monsters.Shipped, 1, new WorldConfig { EnemyTarget = 0 }, Data, Tiles.Shipped);
            player = world.AddPlayer("a", Wearing(worn.Append(Gear.Plain("iron_sword")).ToArray()), Classes.Shipped.Find("warrior"));
            world.MonstersHold = true;
            player.Experience = Leveling.TotalFor(45);
            World.TeachAll(player, SkillRules.MaxRank);
            player.ChangeKit(player.Classes, null);
            player.RefreshStats();
            enemy = Put(world, player, 1.5f);
            return world;
        }

        static void Use(World world, Player player, int slot)
        {
            player.ClearCooldown(player.Skills[slot]);
            player.Mana = player.Stats.MaxMana;
            Assert.IsTrue(world.UseSkill(player.Id, slot, Right * 1.5f));
            Run(world, 1.5f);
        }

        [Test]
        public void ManaSpentStandsAsAWard()
        {
            var world = Caster(out var player, out _, With("iron_armor", "void_devourer"));
            player.Mana = player.Stats.MaxMana;
            float before = player.Mana;
            Assert.IsTrue(world.UseSkill(player.Id, 0, Right * 1.5f));
            float spent = before - player.Mana;
            Assert.Greater(spent, 0);
            Assert.AreEqual(Math.Min(player.Stats.MaxHealth * 0.1f, spent * 0.2f), player.Ward, 0.05f);
        }

        [Test]
        public void SkillsInARowAndThreeDifferentOnesAndTheBlowAfterOne()
        {
            var world = Caster(out var player, out var enemy, With("iron_ring", "black_hydra"));
            float first = Dealt(world, player, enemy);
            Use(world, player, 0);
            Use(world, player, 1);
            Use(world, player, 0);
            Assert.AreEqual(1, Dealt(world, player, enemy) / first, 0.003f, "two kinds");
            Use(world, player, 2);
            Use(world, player, 1);
            Assert.Greater(player.ThreeUntil, world.Tick, "three in a row");

            world = Caster(out player, out enemy, With("iron_ring", "red_dragon"));
            Assert.IsFalse(player.StrikeReady);
            Use(world, player, 0);
            Assert.IsTrue(player.StrikeReady);
            player.Position = enemy.Position - Right;
            Strike(world, player, 1, enemy);
            Assert.IsFalse(player.StrikeReady, "spent by the blow");

            world = Caster(out player, out enemy, With("iron_ring", "vein_eater"));
            var (home, place) = (player.Position, enemy.Position);
            for (int i = 0; i < 8; i++)
            {
                (player.Position, enemy.Position) = (home, place);
                Use(world, player, 0);
            }
            Assert.IsTrue(player.SkillRow.TryGetValue(enemy.Id, out var row), "it struck");
            Assert.AreEqual(7, row.Count, "each use once, however often it strikes");
        }

        [Test]
        public void AKillShortensTheWaits()
        {
            var world = Caster(out var player, out _, With("iron_ring", "void_devourer"));
            player.Mana = player.Stats.MaxMana;
            Assert.IsTrue(world.UseSkill(player.Id, 0, Right * 1.5f));
            int wait = player.CooldownTicks(0);
            var prey = world.SpawnEnemy(Monsters.Dummy, player.Position + new Vec2(1, 0));
            world.Hurt(prey, player, 1e9f);
            Assert.AreEqual(wait - World.Ticks(0.5f), player.CooldownTicks(0));
        }

        [Test]
        public void EitherOfThePairLeavesItsOwnCore()
        {
            int white = 0, ash = 0;
            for (int i = 0; i < 200; i++)
            {
                var world = new World(Maps.Room(20), TileMap.Center(10, 10), Monsters.Shipped, (ulong)(i + 1), new WorldConfig { EnemyTarget = 0 }, Data) { Forge = Forge };
                var player = world.AddPlayer("a", null);
                int felled = i < 20 ? 1 : 2;
                for (int k = 0; k < felled; k++) world.ForceRecord(player, RecordKind.Boss, "gate_twins");
                var boss = world.PlaceBoss(Bosses.Shipped.Find("gate_twins"), player.Position + new Vec2(2, 0), 8);
                world.Wake(boss);
                world.DropFrom(boss);
                white += Cores(world, "core_gate_twins");
                ash += Cores(world, "core_gate_twins_ember");
                if (felled == 1) Assert.AreEqual((i + 1, i + 1), (white, ash), "the first time both");
            }
            Assert.That(white - 20, Is.InRange(27, 65));
            Assert.That(ash - 20, Is.InRange(27, 65));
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
                {
                    var (material, count) = Forge.OwnTrophyOf(core.From).Value;
                    Assert.AreEqual((material, 6 * count), cost.Single(), "its own alone, for one of a pair too");
                }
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
