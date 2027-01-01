using System.IO;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // The bag's slot grid (Inventory.Layout, Docs/UiRework.md 가방 칸): empty slots drawn ahead of time, things moved,
    // swapped and sorted between them, and the layout kept through the network and the save.
    public class BagSlotTests
    {
        static Item Sword(int id) => Item(id, "copper_sword");

        static Item Item(int id, string baseId)
        {
            var item = Gear.Plain(baseId);
            item.Id = id;
            return item;
        }

        static readonly MaterialDefinition Ore = Gear.Data.FindMaterial("copper_ore");
        static readonly ConsumableDefinition Potion = Gear.Data.FindConsumable("healing_potion");
        static readonly RuneDefinition Ember = Gear.Data.FindRune("ember");

        [Test]
        public void AnEmptyBagHasItsSlotsDrawn()
        {
            var bag = new Inventory();
            Assert.AreEqual(Inventory.Slots, bag.Layout.Count);
            Assert.IsTrue(bag.Layout.All(thing => thing == null));
        }

        [Test]
        public void PickupsGoToTheFirstEmptySlot()
        {
            var bag = new Inventory();
            var a = Sword(1);
            var b = Sword(2);
            bag.TryAdd(a);
            bag.AddMaterial(Ore, 3);
            bag.TryAdd(b);
            Assert.AreEqual(0, bag.SlotOf(a));
            Assert.AreEqual(1, bag.SlotOf(Ore));
            Assert.AreEqual(2, bag.SlotOf(b));

            // A gap left by something gone is the next one filled; more of a stack stays in its slot.
            Assert.IsTrue(bag.Remove(a));
            Assert.IsNull(bag.At(0));
            Assert.AreEqual(1, bag.SlotOf(Ore), "the others stay put");
            bag.AddMaterial(Ore, 2);
            Assert.AreEqual(1, bag.SlotOf(Ore));
            bag.AddConsumable(Potion);
            Assert.AreEqual(0, bag.SlotOf(Potion));
        }

        [Test]
        public void AStackUsedUpLeavesItsSlotEmpty()
        {
            var bag = new Inventory();
            bag.AddRune(Ember);
            bag.AddMaterial(Ore, 2);
            Assert.IsTrue(bag.TakeRune(Ember));
            Assert.IsNull(bag.At(0));
            Assert.IsTrue(bag.TakeMaterial(Ore, 2));
            Assert.IsTrue(bag.Layout.All(thing => thing == null));
        }

        [Test]
        public void MoveGoesIntoAnEmptySlotOrSwaps()
        {
            var bag = new Inventory();
            var a = Sword(1);
            bag.TryAdd(a);
            bag.AddMaterial(Ore, 5);

            Assert.IsTrue(bag.Move(0, 10));
            Assert.AreEqual(10, bag.SlotOf(a));
            Assert.IsNull(bag.At(0));

            Assert.IsTrue(bag.Move(1, 10), "onto a slot taken swaps");
            Assert.AreEqual(10, bag.SlotOf(Ore));
            Assert.AreEqual(1, bag.SlotOf(a));

            Assert.IsFalse(bag.Move(0, 3), "nothing to move");
            Assert.IsFalse(bag.Move(1, Inventory.Slots), "past the grid");
            Assert.IsFalse(bag.Move(1, 1));
        }

        [Test]
        public void AFullBagRefusesGearButKeepsEveryStack()
        {
            var bag = new Inventory();
            for (int i = 0; i < Inventory.Capacity; i++) Assert.IsTrue(bag.TryAdd(Sword(i + 1)));
            Assert.IsTrue(bag.IsFull);
            Assert.IsFalse(bag.TryAdd(Sword(99)));
            Assert.AreEqual(Inventory.Capacity, bag.Layout.Count(thing => thing is Item));

            // More kinds of things than slots: the grid grows a row rather than lose a pickup, and shrinks back.
            var kinds = Gear.Data.Materials.Take(Inventory.Slots).ToList();
            foreach (var kind in kinds) bag.AddMaterial(kind);
            Assert.Greater(bag.Layout.Count, Inventory.Slots);
            Assert.AreEqual(0, bag.Layout.Count % Inventory.RowSlots);
            foreach (var kind in kinds) Assert.GreaterOrEqual(bag.SlotOf(kind), 0, kind.Id);
            foreach (var kind in kinds) bag.TakeMaterial(kind);
            Assert.AreEqual(Inventory.Slots, bag.Layout.Count);
        }

        [Test]
        public void UnequipDropsIntoTheSlotAsked()
        {
            var world = new World(Maps.Room(14), TileMap.Center(7, 7), Monsters.Shipped, 1, new WorldConfig { EnemyTarget = 0 }, Gear.Data);
            var player = world.AddPlayer("a", null);
            var sword = Sword(500);
            player.Inventory.TryAdd(sword);
            player.Inventory.Move(player.Inventory.SlotOf(sword), 7);

            // Equipping keeps the slot for what came off; taking it off again goes where it was dropped.
            var worn = player.Equipment[ItemSlot.Weapon];
            Assert.IsTrue(world.EquipItem(player.Id, sword.Id));
            if (worn != null) Assert.AreEqual(7, player.Inventory.SlotOf(worn));
            Assert.IsTrue(world.UnequipItem(player.Id, ItemSlot.Weapon, 12));
            Assert.AreEqual(12, player.Inventory.SlotOf(sword));

            int version = player.InventoryVersion;
            Assert.IsTrue(world.MoveBagSlot(player.Id, 12, 3));
            Assert.AreEqual(3, player.Inventory.SlotOf(sword));
            Assert.Greater(player.InventoryVersion, version);
            Assert.IsFalse(world.MoveBagSlot(player.Id, 12, 3));
        }

        [Test]
        public void SortPacksGearThenStacks()
        {
            var bag = new Inventory();
            bag.AddMaterial(Ore, 4);
            var ring = Item(1, "copper_ring");
            var sword = Sword(2);
            bag.TryAdd(ring);
            bag.AddConsumable(Potion);
            bag.TryAdd(sword);
            bag.Move(bag.SlotOf(sword), 30);

            bag.Sort();
            Assert.AreSame(sword, bag.At(0), "the weapon first");
            Assert.AreSame(ring, bag.At(1));
            Assert.AreSame(Potion, bag.At(2));
            Assert.AreSame(Ore, bag.At(3));
            Assert.IsTrue(bag.Layout.Skip(4).All(thing => thing == null));
            CollectionAssert.AreEqual(new[] { sword, ring }, bag.Items);
        }

        [Test]
        public void TheLayoutGoesOverTheNetwork()
        {
            var bag = new Inventory();
            var a = Sword(1);
            bag.TryAdd(a);
            bag.AddRune(Ember, 2);
            bag.AddConsumable(Potion, 3);
            bag.AddMaterial(Ore, 9);
            bag.Move(0, 17);
            bag.Move(3, 39);

            var stream = new MemoryStream();
            ItemCodec.WriteBag(new BinaryWriter(stream), bag, Gear.Data);
            stream.Position = 0;
            var copy = ItemCodec.ReadBag(new BinaryReader(stream), Gear.Data);

            Assert.AreEqual(17, copy.SlotOf(copy.Find(1)));
            Assert.AreEqual(bag.SlotOf(Ember), copy.SlotOf(Ember));
            Assert.AreEqual(bag.SlotOf(Potion), copy.SlotOf(Potion));
            Assert.AreEqual(39, copy.SlotOf(Ore));
            Assert.AreEqual(9, copy.CountOf(Ore));
        }

        [Test]
        public void TheMoveCommandGoesOverTheNetwork()
        {
            var command = InventoryCommandMessage.Decode(new InventoryCommandMessage(InventoryCommand.MoveSlot, 5, index: 31).Encode());
            Assert.AreEqual(InventoryCommand.MoveSlot, command.Command);
            Assert.AreEqual(5, command.Item);
            Assert.AreEqual(31, command.Index);
        }

        [Test]
        public void TheLayoutIsSaved()
        {
            var bag = new Inventory();
            var a = Sword(1);
            var b = Item(2, "copper_ring");
            bag.TryAdd(a);
            bag.TryAdd(b);
            bag.AddMaterial(Ore, 4);
            bag.AddConsumable(Potion);
            bag.Move(0, 25);
            bag.Move(2, 8);

            var save = CharacterSave.Read(CharacterSave.Write(new Equipment(), bag), Gear.Data);
            var loaded = save.Bag;
            Assert.AreEqual(25, loaded.SlotOf(loaded.Items.Single(item => item.Base.Id == "copper_sword")));
            Assert.AreEqual(1, loaded.SlotOf(loaded.Items.Single(item => item.Base.Id == "copper_ring")));
            Assert.AreEqual(8, loaded.SlotOf(Ore));
            Assert.AreEqual(3, loaded.SlotOf(Potion));
        }

        // A save from before the slots (format 24) has no layout: its things fill the slots in order, gear first.
        [Test]
        public void AnOldSaveFillsTheSlotsInOrder()
        {
            var bag = new Inventory();
            bag.AddMaterial(Ore, 4);
            bag.TryAdd(Sword(1));
            bag.AddRune(Ember);
            bag.Move(0, 20);
            byte[] bytes = CharacterSave.Write(new Equipment(), bag);
            // Format 24 ends before the layout: cut it off and write the older version.
            byte[] old = OldFormat(bytes, bag);

            var loaded = CharacterSave.Read(old, Gear.Data).Bag;
            Assert.AreEqual(24, CharacterSave.Read(old, Gear.Data).Version);
            Assert.AreEqual(0, loaded.SlotOf(loaded.Items[0]));
            Assert.AreEqual(1, loaded.SlotOf(Ember));
            Assert.AreEqual(2, loaded.SlotOf(Ore));
            Assert.AreEqual(4, loaded.CountOf(Ore));
        }

        // The save as format 24 wrote it: the same bytes without the layout at the end, under the older version.
        static byte[] OldFormat(byte[] bytes, Inventory bag)
        {
            var layout = new MemoryStream();
            var w = new BinaryWriter(layout);
            var filled = Enumerable.Range(0, bag.Layout.Count).Where(slot => bag.Layout[slot] != null).ToList();
            w.Write((ushort)filled.Count);
            foreach (int slot in filled)
            {
                w.Write((ushort)slot);
                switch (bag.Layout[slot])
                {
                    case Item item:
                        w.Write((byte)1);
                        w.Write((ushort)bag.Items.ToList().IndexOf(item));
                        break;
                    case RuneDefinition rune:
                        w.Write((byte)2);
                        w.Write(rune.Id);
                        break;
                    case ConsumableDefinition consumable:
                        w.Write((byte)3);
                        w.Write(consumable.Id);
                        break;
                    case MaterialDefinition material:
                        w.Write((byte)4);
                        w.Write(material.Id);
                        break;
                }
            }
            int cut = (int)layout.Length;
            var old = Gear.BeforeEnchants(bytes.Take(bytes.Length - cut).ToArray(), bag.Items.ToArray());
            int at = FindVersion(old);
            System.BitConverter.GetBytes(24).CopyTo(old, at);
            return old;
        }

        static int FindVersion(byte[] bytes)
        {
            for (int i = 0; i + 4 <= bytes.Length; i++)
                if (System.BitConverter.ToInt32(bytes, i) == CharacterSave.FormatVersion) return i;
            throw new System.InvalidOperationException("No format version in the save.");
        }
    }
}
