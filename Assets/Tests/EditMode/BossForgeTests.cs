using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // Boss gear made for certain at a workbench from what the boss leaves (BossForge, Docs/CraftingCombos.md 4.2).
    public class BossForgeTests
    {
        static readonly LootData Data = Gear.Data;
        static readonly BossForge Forge = new BossForge(Data, Bosses.Shipped);
        static readonly MaterialDefinition Essence = Data.FindMaterial(World.Essence);

        static World Bench(out Player player, TileType station = TileType.Workbench)
        {
            var map = Maps.Room(12);
            if (station != TileType.Floor) map[6, 7] = station;
            var world = new World(map, TileMap.Center(6, 6), Monsters.Shipped, 1, new WorldConfig { EnemyTarget = 0 }, Data, Tiles.Shipped) { Forge = Forge };
            player = world.AddPlayer("a", null);
            return world;
        }

        static void Pay(Inventory into, Recipe recipe)
        {
            foreach (var (material, count) in recipe.Ingredients) into.AddMaterial(material, count);
        }

        static void Beat(World world, Player player, string boss) => world.ForceRecord(player, RecordKind.Boss, boss);

        static BossGear Piece(string boss, bool weapon) => Forge.Of(boss).First(g => g.Item.Slot == ItemSlot.Weapon == weapon);

        [Test]
        public void EveryPieceABossDropsIsListedAndNoOther()
        {
            CollectionAssert.IsEmpty(Forge.Errors);
            var bosses = Bosses.Shipped.Bosses.Where(b => !b.IsSecond).Select(b => b.Id).ToHashSet();
            var drops = Data.Bases.Where(b => b.Legendary != null && bosses.Contains(b.Legendary) && !b.IsHidden).ToList();
            CollectionAssert.AreEquivalent(drops, Forge.All.Select(g => g.Item).ToList());
            CollectionAssert.AreEquivalent(bosses, Forge.Bosses.Select(b => b.Id).ToList(), "every boss has gear to make");
            for (int i = 0; i < Forge.All.Count; i++) Assert.AreEqual(i, Forge.IndexOf(Forge.All[i].Recipe));
            Assert.AreEqual(-1, Forge.IndexOf(Data.Recipes[0]));
        }

        [Test]
        public void APieceCostsSoManyFightsItsMetalAndEssence()
        {
            foreach (var gear in Forge.All)
            {
                int fights = gear.Item.Slot == ItemSlot.Weapon ? BossForge.WeaponFights : BossForge.ArmorFights;
                int band = DamageBands.BandOfLevel(gear.Item.Level);
                var takes = gear.Recipe.Ingredients;
                foreach (var (material, count) in Forge.TrophiesOf(gear.Boss.Id))
                    Assert.AreEqual(count * fights, takes.Single(t => t.Material == material).Count, gear.Recipe.Id);
                Assert.AreEqual(BossForge.EssencePerBand * band, takes.Single(t => t.Material == Essence).Count, gear.Recipe.Id);
                Assert.AreEqual(BossForge.Bars(gear.Item), takes.Single(t => t.Material.Id == DamageBands.TierNames[band - 1] + "_bar").Count, gear.Recipe.Id);
                Assert.AreEqual(Forge.TrophiesOf(gear.Boss.Id).Count + 2, takes.Count, gear.Recipe.Id);
                Assert.AreEqual(TileType.Workbench, gear.Recipe.Station);
            }
            Assert.AreEqual(2, Forge.TrophiesOf("gate_twins").Count, "the pair leaves one of each");
        }

        // No two bosses share what their gear is made from, or one could be fought for the other's.
        [Test]
        public void EveryBossHasAMaterialOfItsOwn()
        {
            var all = Forge.Bosses.SelectMany(b => Forge.TrophiesOf(b.Id)).Select(t => t.Material.Id).ToList();
            CollectionAssert.AllItemsAreUnique(all);
            CollectionAssert.DoesNotContain(all, World.RiftShard);
        }

        [Test]
        public void EveryBossLeavesEachFighterItsMaterial()
        {
            foreach (var definition in Forge.Bosses)
            {
                var world = new World(Maps.Room(40), TileMap.Center(20, 20), Monsters.Shipped, 1, new WorldConfig { EnemyTarget = 0 }, Data) { Forge = Forge };
                var boss = world.PlaceBoss(definition, TileMap.Center(20, 20), 12);
                world.DropFrom(boss);
                foreach (var (material, count) in Forge.TrophiesOf(definition.Id))
                    Assert.AreEqual(count, world.GroundLoot.Where(l => l.Material == material).Sum(l => l.Count), $"{definition.Id}: {material.Id}");
            }
        }

        [Test]
        public void APieceIsMadeAsTheBossWouldHaveDroppedIt()
        {
            foreach (bool weapon in new[] { false, true })
            {
                var world = Bench(out var player);
                var gear = Piece("cave_warden", weapon);
                Beat(world, player, "cave_warden");
                Pay(player.Inventory, gear.Recipe);
                Assert.AreEqual(1, world.CraftMany(player.Id, gear.Recipe, 1));
                var made = player.Inventory.Items.Single(i => i.Base == gear.Item);
                Assert.AreEqual(Rarity.Legendary, made.Rarity);
                Assert.IsTrue(made.Id != 0);
                foreach (var (material, _) in gear.Recipe.Ingredients) Assert.AreEqual(0, player.Inventory.CountOf(material), material.Id);
                Assert.AreEqual(0, world.CraftMany(player.Id, gear.Recipe, 1), "nothing left to pay with");
            }
        }

        [Test]
        public void OnlyWhoBeatTheBossMakesItsGearAndOnlyAtAWorkbench()
        {
            var gear = Piece("crystal_queen", false);
            var world = Bench(out var player);
            Pay(player.Inventory, gear.Recipe);
            Beat(world, player, "cave_warden");
            Assert.AreEqual(0, world.CraftMany(player.Id, gear.Recipe, 1), "not beaten");
            Assert.AreEqual(0, world.StartCrafting(player.Id, gear.Recipe, 1));
            Beat(world, player, "crystal_queen");
            Assert.AreEqual(1, world.CraftMany(player.Id, gear.Recipe, 1));

            world = Bench(out player, TileType.Floor);
            Pay(player.Inventory, gear.Recipe);
            Beat(world, player, "crystal_queen");
            Assert.AreEqual(0, world.CraftMany(player.Id, gear.Recipe, 1), "no workbench");
        }

        [Test]
        public void BreakingABossPieceGivesTwoFightsOfItsMaterial()
        {
            foreach (string boss in new[] { "cave_warden", "gate_twins", "old_demon_king" })
            {
                var world = Bench(out var player, TileType.Anvil);
                world.Give(player, Gear.Plain(Piece(boss, false).Item.Id, rarity: Rarity.Legendary));
                var item = player.Inventory.Items.Last();
                Assert.IsTrue(world.SalvageItem(player.Id, item.Id));
                Assert.Greater(player.Inventory.CountOf(Essence), 0);
                foreach (var (material, count) in Forge.TrophiesOf(boss))
                    Assert.AreEqual(count * BossForge.SalvageFights, player.Inventory.CountOf(material), $"{boss}: {material.Id}");
            }
            CollectionAssert.IsEmpty(Forge.SalvageOf(Data.FindBase("iron_sword")));
            CollectionAssert.IsEmpty(Forge.SalvageOf(null));
        }

        // Breaking pieces up never pays for making them: making one and breaking it leaves far less than it took.
        [Test]
        public void MakingAndBreakingLosesMostOfIt()
        {
            foreach (var gear in Forge.All)
                foreach (var (material, count) in Forge.SalvageOf(gear.Item))
                    Assert.LessOrEqual(count * 5, gear.Recipe.Ingredients.Single(i => i.Material == material).Count, gear.Recipe.Id);
        }

        [Test]
        public void ThePlayerMakesItOverTheNetwork()
        {
            var host = new WorldHost(7, Monsters.Shipped, Data, null, new WorldConfig { EnemyTarget = 0 }, Bosses.Shipped, Classes.Shipped, Tiles.Shipped);
            var client = new WorldClient("key", "앨리스", Monsters.Shipped, Bosses.Shipped, Data, Classes.Shipped, new string[0], Tiles.Shipped);
            void Tick(int ticks)
            {
                for (int i = 0; i < ticks; i++)
                {
                    if (client.Step(Vec2.Zero, Vec2.Zero, false) is byte[] input) host.Receive(1, input);
                    host.Tick();
                    foreach (var message in host.TakeOutgoing()) client.Receive(message.Data);
                }
            }
            host.Receive(1, client.JoinMessage());
            Tick(2);
            var player = host.World.FindPlayer(client.PlayerId);
            int x = (int)player.Position.X, y = (int)player.Position.Y;
            host.World.Map[x, y + 1] = TileType.Workbench;
            client.Map[x, y + 1] = TileType.Workbench;
            // The last piece and the last of the sheet's materials: the highest numbers that are sent.
            var gear = Forge.All.Last();
            var mine = client.Forge.All.Last();
            Pay(player.Inventory, gear.Recipe);
            player.Inventory.AddMaterial(Data.Materials.Last(), 3);
            player.InventoryVersion++;
            Tick(3);
            foreach (var (material, count) in gear.Recipe.Ingredients) Assert.GreaterOrEqual(client.Bag.CountOf(material), count, material.Id);
            Assert.GreaterOrEqual(client.Bag.CountOf(Data.Materials.Last()), 3);
            Assert.IsFalse(client.CanCraft(mine.Recipe), "not beaten yet");
            CollectionAssert.IsEmpty(client.ForgeBosses.ToList());

            Beat(host.World, player, gear.Boss.Id);
            Tick(40);
            CollectionAssert.AreEqual(new[] { gear.Boss.Id }, client.ForgeBosses.Select(b => b.Id).ToList());
            Assert.IsTrue(client.CanCraft(mine.Recipe));
            host.Receive(1, client.CraftCommand(mine));
            Tick(5);
            Assert.AreSame(mine.Recipe, client.Crafting, "what is being made shows");
            Tick((int)(client.CraftSeconds(mine.Recipe) * World.TicksPerSecond) + 10);
            Assert.IsNull(client.Crafting);
            Assert.AreEqual(Rarity.Legendary, client.Bag.Items.Single(i => i.Base == gear.Item).Rarity);
        }

        // The sheet says when a boss leaves something materials.csv does not have.
        [Test]
        public void AMissingMaterialIsReported()
        {
            string bosses = File.ReadAllText(RepoFile.Find("Assets/_Project/Data/Bosses/" + BossSheet.BossesFile)).Replace("vein_fang", "no_such_thing");
            string attacks = File.ReadAllText(RepoFile.Find("Assets/_Project/Data/Bosses/" + BossSheet.AttacksFile));
            var forge = new BossForge(Data, BossSheet.Parse(bosses, attacks, Monsters.Shipped));
            Assert.That(forge.Errors.Single(), Does.Contain("no_such_thing"));
        }
    }
}
