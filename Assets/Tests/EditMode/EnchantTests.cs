using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // The smith's enchants (World.Enchanting.cs, Docs/ElementRework.md 4.4), and the elemental weapons of older saves
    // (OldWeapons, 4.5).
    public class EnchantTests
    {
        static readonly LootData Data = Gear.Data;
        static readonly MaterialDefinition Essence = Data.FindMaterial(World.Essence);
        static readonly ClassDefinition Warrior = Classes.Shipped.Find("warrior");
        static readonly ClassDefinition FireMage = Classes.Shipped.Find("fire_mage");

        static World Forge(out Player player, TileType smith = TileType.Anvil)
        {
            var map = Maps.Room(12);
            if (smith != TileType.Floor) map[6, 7] = smith;
            var world = new World(map, TileMap.Center(6, 6), Monsters.Shipped, 1, new WorldConfig { EnemyTarget = 0 }, Data, Tiles.Shipped);
            player = world.AddPlayer("a", null);
            return world;
        }

        static World Room() => new World(Maps.Room(30), TileMap.Center(15, 15), Monsters.Shipped, 1, new WorldConfig { EnemyTarget = 0 }, Data);

        static Item Carry(World world, Player player, string id)
        {
            world.Give(player, Gear.Plain(id));
            return player.Inventory.Items.Last();
        }

        static MonsterDefinition Resisting(string resists)
        {
            var sheet = MonsterSheet.Parse(
            Monsters.Header.Replace("weight\n", "weight,resist\n") + $"wall,벽,1,1000000,0,0,1,0.4,0,0.5,0.5,1,1,{resists}\n");
            CollectionAssert.IsEmpty(sheet.Errors);
            return sheet.Find("wall");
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

        [Test]
        public void EveryElementIsPutOnChangedAndTakenOffForEssenceAndItsMaterial()
        {
            var world = Forge(out var player);
            var sword = Carry(world, player, "iron_sword");
            foreach (var element in World.ElementOrder)
            {
                var (essence, material, count) = World.EnchantCost(sword, element, Data).Value;
                Assert.Greater(essence, 0);
                Assert.Greater(count, 0);
                Assert.IsFalse(world.EnchantItem(player.Id, sword.Id, element), "nothing to pay with");
                player.Inventory.AddMaterial(Essence, essence);
                player.Inventory.AddMaterial(material, count);
                Assert.IsTrue(world.EnchantItem(player.Id, sword.Id, element), $"{element} in place of {sword.Enchant}");
                Assert.AreEqual(element, sword.Enchant);
                Assert.AreEqual(0, player.Inventory.CountOf(Essence));
                Assert.AreEqual(0, player.Inventory.CountOf(material));
                Assert.IsNull(World.EnchantCost(sword, element, Data), "it is that already");
                StringAssert.Contains(ItemText.EnchantLine(element), string.Join("\n", ItemText.Describe(sword)));
            }
            player.Inventory.AddMaterial(Essence, World.DisenchantEssence);
            Assert.IsTrue(world.EnchantItem(player.Id, sword.Id, SkillTag.None));
            Assert.AreEqual(SkillTag.None, sword.Enchant);
            Assert.AreEqual(0, player.Inventory.CountOf(Essence));
            Assert.IsNull(World.EnchantCost(sword, SkillTag.None, Data), "nothing to take off");
        }

        [Test]
        public void ItAsksForWhatIsFoundByTheWeaponsLevelAndMoreTheHigherItIs()
        {
            var ladder = Data.Bases.Where(World_Enchantable).OrderBy(b => b.Level).ToList();
            foreach (var element in World.ElementOrder)
            {
                (int Essence, int Count) last = default;
                foreach (var weapon in ladder)
                {
                    var (essence, material, count) = World.EnchantCost(Gear.Plain(weapon.Id), element, Data).Value;
                    Assert.IsNotNull(material, $"{weapon.Id} {element}");
                    Assert.GreaterOrEqual(essence, last.Essence, weapon.Id);
                    Assert.GreaterOrEqual(count, last.Count, weapon.Id);
                    last = (essence, count);
                }
            }
            var spoken = World.ElementOrder.Select(e => World.EnchantCost(Gear.Plain("mithril_sword"), e, Data).Value.Material.Id).ToList();
            CollectionAssert.AllItemsAreUnique(spoken, "each element its own");
        }

        static bool World_Enchantable(ItemBase b) => b.Slot == ItemSlot.Weapon && !b.IsPickaxe;

        [Test]
        public void OnlyWeaponsAndOnlyByAnAnvilOrTheSmithsStall()
        {
            var world = Forge(out var player, TileType.SmithStall);
            player.Inventory.AddMaterial(Essence, 99);
            foreach (var material in Data.Materials) player.Inventory.AddMaterial(material, 99);
            Assert.IsTrue(world.EnchantItem(player.Id, Carry(world, player, "iron_sword").Id, SkillTag.Dark), "the smith does it at the stall");
            Assert.IsFalse(world.EnchantItem(player.Id, Carry(world, player, "iron_helmet").Id, SkillTag.Dark), "a helmet takes none");
            Assert.IsFalse(world.EnchantItem(player.Id, Carry(world, player, "copper_pickaxe").Id, SkillTag.Dark), "nor a pickaxe");

            var away = Forge(out var far, TileType.Floor);
            far.Inventory.AddMaterial(Essence, 99);
            foreach (var material in Data.Materials) far.Inventory.AddMaterial(material, 99);
            Assert.IsFalse(away.EnchantItem(far.Id, Carry(away, far, "iron_sword").Id, SkillTag.Dark), "no smith near");
        }

        [Test]
        public void AWornWeaponStrikesAsItAtOnceAndEveryoneSeesIt()
        {
            var world = Forge(out var player);
            player.Equip(Gear.Plain("iron_sword"));
            player.Inventory.AddMaterial(Essence, 99);
            foreach (var material in Data.Materials) player.Inventory.AddMaterial(material, 99);
            Assert.AreEqual(SkillTag.None, World.ElementsOf(player.Stats.AttackTags));
            Assert.IsTrue(world.EnchantItem(player.Id, player.Equipment[ItemSlot.Weapon].Id, SkillTag.Holy));
            Assert.AreEqual(SkillTag.Holy, World.ElementsOf(player.Stats.AttackTags));
            foreach (var element in World.ElementOrder.Append(SkillTag.None))
                Assert.AreEqual(element, PlayerFlags.EnchantOf(PlayerFlags.EnchantBits(element)), "on the wire");
        }

        [Test]
        public void TheWorkOfTheAnvilLeavesItAlone()
        {
            var world = Forge(out var player);
            foreach (var material in Data.Materials) player.Inventory.AddMaterial(material, 99);
            var sword = Carry(world, player, "iron_sword");
            Assert.IsTrue(world.EnchantItem(player.Id, sword.Id, SkillTag.Cold));
            Assert.IsTrue(world.UpgradeItem(player.Id, sword.Id));
            var older = Carry(world, player, "copper_sword");
            Assert.IsTrue(world.EnchantItem(player.Id, older.Id, SkillTag.Fire));
            Assert.IsTrue(world.UpgradeItem(player.Id, older.Id) && world.UpgradeItem(player.Id, older.Id));
            Assert.IsTrue(world.TransferUpgrade(player.Id, sword.Id));
            Assert.AreEqual(SkillTag.Cold, sword.Enchant);
            Assert.AreEqual(SkillTag.Fire, older.Enchant);
        }

        // A plain skill strikes as the enchant; one with an element of its own keeps its tags, and only what resists it
        // gives half way (Docs/ElementRework.md 4.4).
        [Test]
        public void PlainSkillsTakeItAndElementalOnesKeepTheirOwn()
        {
            var world = Room();
            var warrior = world.AddPlayer("a", Gear.Enchanted("iron_sword", SkillTag.Cold), Warrior);
            foreach (var skill in Warrior.Skills.Where(s => World.ElementsOf(s.Tags) == SkillTag.None && PlayerStats.TakesEnchant(s)))
                Assert.AreEqual(SkillTag.Cold | SkillTag.Enchanted, warrior.ContextFor(skill) & (World.ElementTags | SkillTag.Enchanted), skill.Id);
            var mage = world.AddPlayer("b", Gear.Enchanted("iron_staff", SkillTag.Cold), FireMage);
            foreach (var skill in FireMage.Skills.Where(s => World.ElementsOf(s.Tags) == SkillTag.Fire))
                Assert.AreEqual(SkillTag.Fire, mage.ContextFor(skill) & (World.ElementTags | SkillTag.Enchanted), skill.Id);
            foreach (var summon in Classes.Shipped.Classes.SelectMany(c => c.Skills).Where(s => s.Kind == SkillKind.Summon))
                Assert.AreEqual(0, (int)(mage.ContextFor(summon) & SkillTag.Enchanted), summon.Id);
        }

        static int Dealt(MonsterDefinition monster, SkillTag enchant, SkillTag skill)
        {
            // A weapon strong enough that rounding to whole damage does not hide the half.
            const string strong = "empty_throne_scepter";
            var world = Room();
            var player = world.AddPlayer("a", enchant == SkillTag.None ? Gear.Wearing(strong) : Gear.Enchanted(strong, enchant), FireMage);
            var enemy = world.SpawnEnemy(monster, player.Position + new Vec2(3, 0));
            World.TeachAll(player, 1);
            var fireball = player.Skills.First(k => k != null && k.Id == "fireball");
            Assume.That(fireball.Tags & skill, Is.EqualTo(skill));
            Assert.IsTrue(world.UseSkill(player.Id, player.Skills.ToList().IndexOf(fireball), new Vec2(1, 0)));
            return Run(world, World.Ticks(1)).First(e => e.Type == SimEventType.Hit && e.Target == enemy.Id).Amount;
        }

        [Test]
        public void AFireMageGetsHalfWayAtWhatResistsFireWithColdOnTheStaff()
        {
            var wall = Resisting("fire:50");
            Assume.That(wall.Resists.Of(SkillTag.Fire), Is.EqualTo(50));
            int plain = Dealt(wall, SkillTag.None, SkillTag.Fire), cold = Dealt(wall, SkillTag.Cold, SkillTag.Fire);
            Assert.AreEqual(1.5, cold / (double)plain, 0.02, "(50% + 100%) / 2 of 50%");
            Assert.AreEqual(plain, Dealt(wall, SkillTag.Fire, SkillTag.Fire), "its own element brings nothing");
            var open = Resisting("cold:50");
            Assert.AreEqual(Dealt(open, SkillTag.None, SkillTag.Fire), Dealt(open, SkillTag.Cold, SkillTag.Fire), "and it never takes away");
        }

        // An enchant picks the element, it is not more damage: on what is neither weak nor strong the basic attack for twenty
        // seconds comes to within a few hundredths of the same weapon plain.
        [Test]
        public void OnWhatMindsNoElementItIsAboutTheSameDamage()
        {
            float Total(SkillTag enchant, string weapon)
            {
                float sum = 0;
                for (ulong seed = 1; seed <= 6; seed++)
                {
                    var world = new World(Maps.Room(30), TileMap.Center(15, 15), Monsters.Shipped, seed, new WorldConfig { EnemyTarget = 0 }, Data);
                    var player = world.AddPlayer("a", enchant == SkillTag.None ? Gear.Wearing(weapon) : Gear.Enchanted(weapon, enchant));
                    var wall = world.SpawnEnemy(Resisting(""), player.Position + new Vec2(0, -1));
                    world.MovePlayer(player.Id, player.Position, new Vec2(0, -1), 1);
                    world.SetAttacking(player.Id, true);
                    var spot = wall.Position;
                    for (int i = 0; i < World.Ticks(30); i++)
                    {
                        world.Step();
                        wall.Position = spot;
                    }
                    sum += wall.MaxHealth - wall.Health;
                }
                return sum;
            }
            foreach (string weapon in new[] { "mithril_sword", "mithril_bow", "mithril_greatsword", "mithril_dagger" })
            {
                float plain = Total(SkillTag.None, weapon);
                foreach (var element in World.ElementOrder)
                {
                    float share = Total(element, weapon) / plain - 1;
                    TestContext.Out.WriteLine($"{weapon} {element} {share:P1}");
                    Assert.That(share, Is.InRange(-0.03f, 0.03f), $"{weapon} {element}");
                }
            }
        }

        // What gear gives an element is for attacks that are of it by themselves: with a prefix of fire damage already on, a
        // fire enchant on a plain sword would be that much more damage for nothing (Docs/BalanceCheck.md 19).
        [Test]
        public void GearsElementDamageIsNotForAnElementTheEnchantLends()
        {
            var blazing = Gear.Data.FindAffix("blazing").Tiers[0];
            Equipment Sword(SkillTag enchant)
            {
                var sword = Gear.Plain("mithril_sword", 0, Rarity.Rare,
                    new ItemAffix(blazing, new Modifier(StatType.Damage, ModifierKind.Increased, 30, SkillTag.Fire)));
                sword.Enchant = enchant;
                var equipment = new Equipment();
                equipment.Equip(sword);
                return equipment;
            }
            PlayerStats plain = PlayerStats.From(Sword(SkillTag.None)), fire = PlayerStats.From(Sword(SkillTag.Fire));
            Assert.AreEqual(SkillTag.Fire, World.ElementsOf(fire.AttackTags));
            Assert.AreEqual(plain.Damage, fire.Damage, 0.01f);
            foreach (var skill in Warrior.Skills.Where(s => World.ElementsOf(s.Tags) == SkillTag.None && PlayerStats.TakesEnchant(s)))
                Assert.AreEqual(plain.SkillDamageFor(plain.ContextFor(skill)), fire.SkillDamageFor(fire.ContextFor(skill)), 0.01f, skill.Id);
            Assert.AreEqual(1.3f, fire.SkillDamageFor(SkillTag.Melee | SkillTag.Fire) / fire.SkillDamageFor(SkillTag.Melee), 0.01f, "a fire skill still grows by it");
        }

        // ---- saves

        static byte[] Bytes(Action<BinaryWriter> write)
        {
            using var stream = new MemoryStream();
            using (var w = new BinaryWriter(stream, Encoding.UTF8, leaveOpen: true)) write(w);
            return stream.ToArray();
        }

        static byte[] Replace(byte[] data, byte[] from, byte[] to)
        {
            var result = new List<byte>();
            int found = 0;
            for (int i = 0; i < data.Length;)
            {
                if (i + from.Length <= data.Length && data.AsSpan(i, from.Length).SequenceEqual(from))
                {
                    result.AddRange(to);
                    i += from.Length;
                    found++;
                }
                else result.Add(data[i++]);
            }
            Assert.Greater(found, 0, "the piece is in the save");
            return result.ToArray();
        }

        // The item as an older save had it: under the old name, at the top of its old damage, no enchant after it.
        static byte[] AsOld(Item item, string oldId, int damage) => Bytes(w =>
        {
            w.Write(oldId);
            w.Write((short)item.Level);
            w.Write((byte)((int)item.Rarity | item.Upgrade << 4));
            w.Write((byte)2);
            w.Write(damage);
            w.Write(7);
            w.Write((byte)item.Affixes.Count);
            foreach (var affix in item.Affixes)
            {
                w.Write(affix.Affix.Id);
                w.Write((byte)affix.Tier.Number);
                w.Write(affix.Modifier.Value);
            }
            w.Write((byte)item.Sockets.Count);
            foreach (var rune in item.Sockets) w.Write(rune?.Id ?? "");
        });

        static Item Worked(string id)
        {
            var item = Gear.Plain(id, 2, Rarity.Rare, Gear.Affix("embered", 2));
            item.Upgrade = 3;
            item.TryInsertRune(0, Data.FindRune("ember"), Data.Runewords);
            return item;
        }

        static void IsTheOldOne(Item item, string oldId)
        {
            Assert.IsNotNull(item, oldId);
            Assert.AreEqual(OldWeapons.NowCalled(oldId), item.Base.Id);
            Assert.AreEqual(OldWeapons.ElementOf(oldId), item.Enchant, oldId);
            Assert.AreEqual(3, item.Upgrade, oldId);
            Assert.AreEqual(Rarity.Rare, item.Rarity);
            Assert.AreEqual("embered", item.Affixes.Single().Affix.Id);
            Assert.AreEqual("ember", item.Sockets[0]?.Id);
            Assert.AreEqual(item.Base.Implicits.Count, item.Implicits.Count);
            for (int i = 0; i < item.Implicits.Count; i++) Assert.That((int)item.Implicits[i].Value, Is.InRange(item.Base.Implicits[i].Min, item.Base.Implicits[i].Max));
        }

        [Test]
        public void EveryOldElementalWeaponComesBackAsTheNewOneWithItsElement()
        {
            Assert.AreEqual(20, OldWeapons.Ids.Count(), "nineteen, and the hydra's spear that was one of them for a while");
            foreach (string id in OldWeapons.Ids)
            {
                var warnings = new List<string>();
                using var r = new BinaryReader(new MemoryStream(AsOld(Worked(OldWeapons.NowCalled(id)), id, 100000)));
                var item = SavedItems.Read(r, Data, warnings, enchanted: false, cored: false);
                CollectionAssert.IsEmpty(warnings);
                IsTheOldOne(item, id);
                Assert.AreEqual(item.Base.Implicits[0].Max, (int)item.Implicits[0].Value, "the best of the old is the best of the new");
                Assert.AreEqual(r.BaseStream.Length, r.BaseStream.Position, "nothing left over");
            }
        }

        [Test]
        public void AnOldCharacterKeepsThemInHandInTheBagAsSpareAndInTheRecords()
        {
            var equipment = new Equipment();
            var hand = Worked("serrated_blade");
            var spare = Worked("horn_bow");
            var carried = Worked("scorpion_tail_staff");
            equipment.Equip(hand);
            equipment.EquipSpare(spare);
            var bag = new Inventory();
            bag.TryAdd(carried);
            var now = CharacterSave.Write(equipment, bag, records: new[] { ("Gear", "oak_staff", 1) });
            var old = now;
            foreach (var (item, id) in new[] { (hand, "flame_blade"), (spare, "frost_bow"), (carried, "scorpion_weapon") })
                old = Replace(old, Bytes(w => SavedItems.Write(w, item)), AsOld(item, id, 9));
            old = Replace(old, Bytes(w => w.Write("oak_staff")), Bytes(w => w.Write("frost_staff")));
            Assert.AreEqual(CharacterSave.FormatVersion, BitConverter.ToInt32(old, 4));
            BitConverter.GetBytes(CharacterSave.EnchantVersion - 1).CopyTo(old, 4);

            var save = CharacterSave.Read(old, Data);
            CollectionAssert.IsEmpty(save.Warnings);
            IsTheOldOne(save.Equipment[ItemSlot.Weapon], "flame_blade");
            IsTheOldOne(save.Equipment.Spare, "frost_bow");
            IsTheOldOne(save.Bag.Items.Single(), "scorpion_weapon");
            Assert.IsTrue(save.Records.Any(r => r.Kind == "Gear" && r.Id == "oak_staff"), "the codex still knows it");
            CharacterSave.ReadSummary(old);
        }

        [Test]
        public void AnEnchantIsKeptInTheSaveAndOnTheWire()
        {
            foreach (var element in World.ElementOrder)
            {
                var item = Worked("iron_sword");
                item.Enchant = element;
                var equipment = new Equipment();
                equipment.Equip(item);
                Assert.AreEqual(element, CharacterSave.Read(CharacterSave.Write(equipment, new Inventory()), Data).Equipment[ItemSlot.Weapon].Enchant);
            }
        }

        [Test]
        public void AnOldWorldKeepsThemInItsChests()
        {
            var world = Forge(out var player);
            var kept = Worked("wolf_fang_bow");
            world.Give(player, kept);
            kept = player.Inventory.Items.Single();
            var chest = Data.FindMaterial("chest");
            player.Inventory.AddMaterial(chest);
            Assert.IsTrue(world.PlaceTile(player.Id, chest));
            Assert.IsTrue(world.MoveItem(player.Id, kept.Id, intoChest: true), "into the chest");
            Assert.AreEqual(1, world.Chests.Single().Contents.Items.Count);
            var old = Replace(WorldSave.Write(world, 1, 0), Bytes(w => SavedItems.Write(w, kept)), AsOld(kept, "frostfang_bow", 9));
            int at = old.AsSpan().IndexOf(BitConverter.GetBytes(WorldSave.FormatVersion));
            BitConverter.GetBytes(WorldSave.EnchantVersion - 1).CopyTo(old, at);
            var save = WorldSave.Read(old, Tiles.Shipped, Data);
            IsTheOldOne(save.Chests.SelectMany(c => c.Contents.Items).Single(), "frostfang_bow");
        }

        [Test]
        public void AnAssemblerSetToAnOldOneMakesTheNew()
        {
            var world = new World(Maps.Room(16), TileMap.Center(8, 8), Monsters.Shipped, 1, new WorldConfig { EnemyTarget = 0 }, Data, Tiles.Shipped);
            var player = world.AddPlayer("a", null);
            var assembler = Data.FindMaterial("assembler");
            player.Inventory.AddMaterial(assembler);
            Assert.IsTrue(world.PlaceTile(player.Id, assembler));
            var recipe = Data.Recipes.Single(r => r.Id == "serrated_blade");
            Assert.IsTrue(world.SetRecipe(player.Id, recipe));
            var old = Replace(WorldSave.Write(world, 1, 0), Bytes(w => w.Write("serrated_blade")), Bytes(w => w.Write("flame_blade")));
            int at = old.AsSpan().IndexOf(BitConverter.GetBytes(WorldSave.FormatVersion));
            BitConverter.GetBytes(WorldSave.EnchantVersion - 1).CopyTo(old, at);
            Assert.AreSame(recipe, WorldSave.Read(old, Tiles.Shipped, Data).Machines.Single().Recipe);
        }

        // ---- crystals and runes of the three new elements (Docs/ElementRework.md 4.1, 4.2)

        [TestCase("support_poison", SkillTag.Poison)]
        [TestCase("support_dark", SkillTag.Dark)]
        [TestCase("support_holy", SkillTag.Holy)]
        public void ACrystalGivesASkillItsElementAheadOfTheEnchant(string id, SkillTag element)
        {
            var world = Room();
            var player = world.AddPlayer("a", Gear.Wearing("iron_sword"), Classes.Shipped.Find("warrior"));
            var bash = Classes.Skill("shield_bash");
            Assert.IsNotNull(world.EnchantForTest(player, SkillTag.Fire));
            Assert.AreEqual(SkillTag.Fire, World.ElementsOf(player.ContextFor(bash)), "the enchant's while it has none");
            var crystal = Data.FindMaterial(id);
            player.Inventory.AddMaterial(crystal);
            Assert.IsTrue(world.AddSupport(player.Id, bash, crystal));
            Assert.AreEqual(element, World.ElementsOf(player.ContextFor(bash)), "the crystal's, not the enchant's");
            Assert.IsTrue(Data.Recipes.Any(r => r.Material == crystal), "made at the anvil");
        }

        [TestCase("venom", SkillTag.Poison)]
        [TestCase("gloom", SkillTag.Dark)]
        [TestCase("halo", SkillTag.Holy)]
        public void ARuneOfEachNewElementRaisesItOnAWeaponAndGuardsOnArmor(string id, SkillTag element)
        {
            var rune = Data.FindRune(id);
            float Of(StatType stat, string piece)
            {
                var item = Gear.Plain(piece, 1);
                Assert.IsTrue(item.TryInsertRune(0, rune, Data.Runewords));
                return item.Modifiers().Where(m => m.Stat == stat && m.Tags == element).Sum(m => m.Value);
            }
            Assert.AreEqual(12, Of(StatType.Damage, "iron_sword"));
            Assert.AreEqual(8, Of(StatType.Resistance, "iron_armor"));
        }
    }
}
