using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // The knight's shield slot (ItemSlot.Shield, Docs/Weapons.md 방패 칸, 2026-12-29): only a knight wears one, it takes no
    // weapon's place, and no shield is lost when its wearer is no knight any more or when a save still has it as a weapon.
    public class ShieldSlotTests
    {
        static readonly ClassDefinition Knight = Classes.Shipped.Find("warrior");
        static readonly ClassDefinition Mage = Classes.Shipped.Find("fire_mage");

        static World Room()
        {
            var map = Maps.Room(12);
            map[6, 7] = TileType.Workbench;
            return new World(map, TileMap.Center(6, 6), Monsters.Shipped, 1, new WorldConfig { EnemyTarget = 0 }, Gear.Data);
        }

        static Player Join(World world, Equipment worn, params ClassDefinition[] classes)
        {
            var player = world.AddPlayer("a", worn, classes);
            player.Experience = Leveling.TotalFor(45);
            player.Inventory.AddMaterial(Gear.Data.FindMaterial("coin"), 100000);
            return player;
        }

        static Item Carry(World world, Player player, string id)
        {
            var item = world.DropItem(Gear.Plain(id), player.Position).Item;
            Assert.IsTrue(player.Inventory.TryAdd(item));
            return item;
        }

        static void Fill(Player player)
        {
            while (player.Inventory.TryAdd(Gear.Plain("copper_ring"))) { }
        }

        [Test]
        public void AShieldIsNoWeaponAndGuardsAlone()
        {
            var shield = Gear.Data.FindBase("iron_shield");
            Assert.AreEqual(ItemSlot.Shield, shield.Slot);
            Assert.AreEqual(SlotCategory.Armor, shield.Category);
            Assert.IsNull(shield.Kind);
            CollectionAssert.AreEqual(new[] { StatType.Armor }, shield.Implicits.Select(i => i.Stat));
            Assert.IsNull(Gear.Data.WeaponKinds.FirstOrDefault(k => k.Id == "shield"));
            Assert.IsTrue(Gear.Data.Affixes.Where(a => a.AllowedOn(ItemSlot.Shield)).SelectMany(a => a.Tiers).All(t => !PlayerStats.IsAttackStat(t.Modifier.Stat)));
        }

        [Test]
        public void OnlyAKnightWearsOneAndBothWeaponsStay()
        {
            var world = Room();
            var mage = Join(world, Gear.Wearing("copper_staff"), Mage);
            var hers = Carry(world, mage, "copper_shield");
            Assert.IsFalse(world.EquipItem(mage.Id, hers.Id), "a fire mage has no shield slot");
            Assert.IsFalse(world.EquipSpare(mage.Id, hers.Id), "nor is it a spare weapon");
            CollectionAssert.Contains(mage.Inventory.Items, hers);

            var worn = Gear.Wearing("copper_sword");
            worn.EquipSpare(Gear.Plain("copper_staff"));
            // A knight picked second is a knight too.
            var knight = Join(world, worn, Mage, Knight);
            var shield = Carry(world, knight, "copper_shield");
            Assert.IsTrue(world.EquipItem(knight.Id, shield.Id));
            Assert.AreSame(shield, knight.Equipment[ItemSlot.Shield]);
            Assert.AreEqual("copper_sword", knight.Equipment[ItemSlot.Weapon].Base.Id);
            Assert.AreEqual("copper_staff", knight.Equipment.Spare.Base.Id);
            Assert.IsTrue(World.HasShield(knight));
            float armor = knight.Stats.Armor, damage = knight.Stats.Damage;
            Assert.IsTrue(knight.Stats.Wields(SkillTag.Magic), "the staff in the spare slot keeps the mage's skills whole");
            Assert.IsTrue(world.SwapWeapons(knight.Id));
            Assert.AreSame(shield, knight.Equipment[ItemSlot.Shield], "a swap leaves the shield");
            Assert.IsTrue(world.UnequipItem(knight.Id, ItemSlot.Shield));
            CollectionAssert.Contains(knight.Inventory.Items, shield);
            Assert.IsTrue(world.SwapWeapons(knight.Id));
            Assert.AreEqual(damage, knight.Stats.Damage, 0.001f, "a shield adds armor, never damage");
            Assert.Less(knight.Stats.Armor, armor);
        }

        [Test]
        public void GivingTheKnightUpPutsTheShieldInTheBag()
        {
            var world = Room();
            var player = Join(world, Gear.Wearing("copper_sword", "copper_shield"), Knight);
            var shield = player.Equipment[ItemSlot.Shield];
            Assert.IsNotNull(shield);
            Assert.IsTrue(world.ChangeClasses(player.Id, new[] { Knight, Mage }, null));
            Assert.AreSame(shield, player.Equipment[ItemSlot.Shield], "still a knight");

            int version = player.InventoryVersion;
            Assert.IsTrue(world.ChangeClasses(player.Id, new[] { Mage }, null));
            Assert.IsNull(player.Equipment[ItemSlot.Shield]);
            CollectionAssert.Contains(player.Inventory.Items, shield);
            Assert.Greater(player.InventoryVersion, version);
        }

        [Test]
        public void AFullBagKeepsTheKnight()
        {
            var world = Room();
            var player = Join(world, Gear.Wearing("copper_sword", "copper_shield"), Knight);
            Fill(player);
            var coin = Gear.Data.FindMaterial("coin");
            int coins = player.Inventory.CountOf(coin);
            Assert.IsFalse(world.ChangeClasses(player.Id, new[] { Mage }, null));
            Assert.AreEqual(coins, player.Inventory.CountOf(coin), "nothing paid");
            Assert.IsNotNull(player.Equipment[ItemSlot.Shield]);
            CollectionAssert.AreEqual(new[] { Knight }, player.Classes);

            player.Inventory.Remove(player.Inventory.Items[0]);
            Assert.IsTrue(world.ChangeClasses(player.Id, new[] { Mage }, null));
            Assert.IsTrue(player.Inventory.IsFull);
        }

        // The sheets as they were while a shield was a weapon with damage, so a save can be written as then.
        static LootData Before()
        {
            string Read(string file) => File.ReadAllText(RepoFile.Find("Assets/_Project/Data/Loot/" + file));
            string bases = Regex.Replace(Read(LootSheets.BasesFile), @"^(\w+_shield,[^,]*),shield,(\d+),,(Armor[^,\r]*)", "$1,weapon,$2,melee,Damage+40~50;$3", RegexOptions.Multiline);
            var data = LootSheets.Parse(bases, Read(LootSheets.AffixesFile), Read(LootSheets.RunesFile), Read(LootSheets.RunewordsFile),
                Read(LootSheets.ConsumablesFile), Read(LootSheets.MaterialsFile), Read(LootSheets.RecipesFile), Read(LootSheets.SetsFile), Read(WeaponKind.File), Read(LootSheets.CoresFile));
            Assert.AreEqual(ItemSlot.Weapon, data.FindBase("copper_shield").Slot);
            return data;
        }

        static Item Old(LootData data, string id, params ItemAffix[] affixes)
        {
            var itemBase = data.FindBase(id);
            return new Item(itemBase, itemBase.Level, Rarity.Rare, itemBase.Implicits.Select(r => new Modifier(r.Stat, r.Kind, r.Max, r.Tags)).ToList(), affixes, 0) { Upgrade = 2 };
        }

        [TestCase(false)]
        [TestCase(true)]
        public void AnOldSavesShieldGoesToItsSlotFromEitherHand(bool spare)
        {
            var before = Before();
            var worn = new Equipment();
            var sharp = Gear.Data.Affixes.First(a => a.AllowedOn(ItemSlot.Weapon) && a.Tiers[0].Modifier.Stat == StatType.Damage);
            var shield = Old(before, "iron_shield", Gear.Affix(sharp.Id, 30));
            var sword = Old(before, "iron_sword");
            worn.Equip(spare ? sword : shield);
            worn.EquipSpare(spare ? shield : sword);
            var save = CharacterSave.Read(CharacterSave.Write(worn, new Inventory()), Gear.Data);
            CollectionAssert.IsEmpty(save.Warnings);
            var moved = save.Equipment[ItemSlot.Shield];
            Assert.AreEqual("iron_shield", moved.Base.Id);
            Assert.AreEqual(2, moved.Upgrade);
            var guard = Gear.Data.FindBase("iron_shield").Implicits.Single();
            Assert.AreEqual(guard.Max, moved.Implicits.Single().Value, "its armor, not its old damage");
            Assert.AreEqual("iron_sword", save.Equipment[ItemSlot.Weapon].Base.Id, "the weapon is in hand");
            Assert.IsNull(save.Equipment.Spare);

            var world = Room();
            var knight = world.AddPlayer("a", save.Equipment, save.Bag, Knight);
            Assert.AreSame(moved, knight.Equipment[ItemSlot.Shield]);
            var bare = world.AddPlayer("b", CharacterSave.Read(CharacterSave.Write(worn, new Inventory()), Gear.Data).Equipment, new Inventory(), Knight);
            bare.Unequip(ItemSlot.Shield);
            Assert.AreEqual(bare.Stats.Damage, knight.Stats.Damage, 0.001f, "the old shield's damage affix gives nothing, as in the spare slot");
            Assert.IsTrue(ItemText.Describe(moved).Any(l => l.Contains("공격 능력치는")));
        }

        [Test]
        public void AnOldSaveOfNoKnightKeepsItsShieldsInTheBagEvenFull()
        {
            var before = Before();
            var worn = new Equipment();
            worn.Equip(Old(before, "iron_shield"));
            worn.EquipSpare(Old(before, "copper_shield"));
            var bag = new Inventory();
            while (bag.TryAdd(Old(before, "copper_ring"))) { }
            var save = CharacterSave.Read(CharacterSave.Write(worn, bag), Gear.Data);
            CollectionAssert.IsEmpty(save.Warnings);
            var player = Room().AddPlayer("a", save.Equipment, save.Bag, Mage);
            Assert.IsNull(player.Equipment[ItemSlot.Shield]);
            Assert.AreEqual(Inventory.Capacity + 2, player.Inventory.Items.Count);
            CollectionAssert.IsSubsetOf(new[] { "iron_shield", "copper_shield" }, player.Inventory.Items.Select(i => i.Base.Id));
            Assert.AreEqual(player.Inventory.Items.Count, player.Inventory.Items.Select(i => i.Id).Distinct().Count(), "each has its own number");
            Assert.IsTrue(player.Inventory.IsFull);
            Assert.IsFalse(player.Inventory.TryAdd(Gear.Plain("copper_ring")));

            // And they are still there when it is saved and opened again.
            var again = CharacterSave.Read(CharacterSave.Write(player.Equipment, player.Inventory), Gear.Data);
            Assert.AreEqual(Inventory.Capacity + 2, again.Bag.Items.Count);
        }
    }
}
