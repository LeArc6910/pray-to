using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // Saves written by games already given out, kept as they were (DevTools/Game.Core.Tests/SaveSamples/<version>.bytes,
    // a bundle as [전부 내보내기] writes it), and read by today's game (Docs/Updates.md, 저장 호환). The other save tests
    // write with today's code and cut the bytes down to an older format; no later change can touch these.
    public class SaveSampleTests
    {
        const string Folder = "DevTools/Game.Core.Tests/SaveSamples";
        const string First = "0.190.0";
        const ulong Seed = 7;
        const int Side = 8;
        const long Now = 1_798_416_000;

        static string FolderPath() => Path.GetDirectoryName(RepoFile.Find(Folder + "/" + First + ".bytes"));

        static IEnumerable<string> Samples() => Directory.GetFiles(FolderPath(), "*.bytes").Select(Path.GetFileNameWithoutExtension);

        [TestCaseSource(nameof(Samples))]
        public void ASaveOfAnOlderGameStillReads(string version)
        {
            var saves = SaveBundle.Read(File.ReadAllBytes(Path.Combine(FolderPath(), version + ".bytes"))).ToDictionary(s => s.Key, s => s.Data);

            var character = CharacterSave.Read(saves[SaveKeys.Character("모험가")], Gear.Data);
            Assert.IsEmpty(character.Warnings, "nothing of the character was lost");
            var sword = character.Equipment[ItemSlot.Weapon];
            Assert.AreEqual("copper_sword", sword.Base.Id);
            Assert.AreEqual(2, sword.Affixes.Count);
            Assert.AreEqual("ember", sword.Sockets[0].Id);
            Assert.AreEqual("iron_bow", character.Bag.Items.Single().Base.Id);
            Assert.AreEqual(2, character.Bag.CountOf(Gear.Data.FindRune("ember")));
            Assert.AreEqual(4, character.Bag.CountOf(Gear.Data.FindConsumable("healing_potion")));
            Assert.AreEqual(17, character.Bag.CountOf(Gear.Data.FindMaterial("stone")));
            Assert.AreEqual(1234, character.Experience);
            CollectionAssert.AreEqual(new[] { "warrior", "fire_mage" }, character.Classes);
            Assert.AreEqual(3, character.JourneyStep);
            Assert.IsTrue(character.JourneyTaken);
            Assert.AreEqual(("pet_bat", "보리"), character.PetNames.Single());
            Assert.AreEqual(5400, character.PlayedSeconds);
            Assert.AreEqual(Now, character.LastPlayedAt);
            Assert.AreEqual(2, character.EndingsSeen);

            var world = WorldSave.Read(saves[SaveKeys.World("내 월드")], Tiles.Shipped, Gear.Data);
            Assert.IsEmpty(world.Warnings, "nothing of the world was lost");
            Assert.AreEqual(Seed, world.Seed);
            Assert.AreEqual(Now, world.SavedAt);
            Assert.AreEqual(1, world.Tiles.Count, "the wall built");
            Assert.AreEqual("mushroom_spore", world.Crops.Single().Crop.Seed.Id);
            // It opens as a world to play on, too.
            var host = Host();
            host.Restore(world);
            host.World.Step();

            var map = MapSave.Read(saves[SaveKeys.Map(Seed, "모험가")], Side, Side);
            CollectionAssert.AreEqual(Seen(), map);
        }

        // Writes today's sample, to run by hand when a version is given out and the saves' format has changed since the
        // last sample: dotnet test DevTools/Game.Core.Tests --filter WriteTodaysSample -- NUnit.ExplicitMode=None
        [Test, Explicit("writes a file into the repository")]
        public void WriteTodaysSample()
        {
            string version = File.ReadAllText(RepoFile.Find("VERSION")).Trim();
            string root = Path.GetDirectoryName(RepoFile.Find("VERSION"));
            string path = Path.Combine(root, Folder, version + ".bytes");
            Assert.IsFalse(File.Exists(path), "a sample of a version given out is never written again");
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllBytes(path, SaveBundle.Write(new[]
            {
                (SaveKeys.Character("모험가"), Character()),
                (SaveKeys.World("내 월드"), WorldOfToday()),
                (SaveKeys.Map(Seed, "모험가"), MapSave.Write(Seen(), Side, Side)),
            }));
        }

        static WorldHost Host() =>
            new WorldHost(Seed, Monsters.Shipped, Gear.Data, null, new WorldConfig { EnemyTarget = 0 }, Bosses.Shipped, Classes.Shipped, Tiles.Shipped);

        static bool[] Seen() => Enumerable.Range(0, Side * Side).Select(i => i % 3 == 0).ToArray();

        static byte[] Character()
        {
            var ember = Gear.Data.FindRune("ember");
            var equipment = new Equipment();
            var sword = Gear.Plain("copper_sword", 2, Rarity.Rare, Gear.Affix("sharp", 2), Gear.Affix("swift", 4));
            sword.TryInsertRune(0, ember, Gear.Data.Runewords);
            equipment.Equip(sword);
            equipment.Equip(Gear.Plain("copper_helmet"));
            var bag = new Inventory();
            bag.TryAdd(Gear.Plain("iron_bow", 1, Rarity.Uncommon, Gear.Affix("swift", 5)));
            bag.AddRune(ember, 2);
            bag.AddConsumable(Gear.Data.FindConsumable("healing_potion"), 4);
            bag.AddMaterial(Gear.Data.FindMaterial("stone"), 17);
            return CharacterSave.Write(equipment, bag, 1234, classes: new[] { "warrior", "fire_mage" }, journeyStep: 3, journeyTaken: true,
                pet: "pet_bat", petExperience: new[] { ("pet_bat", 50) }, petNames: new[] { ("pet_bat", "보리") }, playedSeconds: 5400,
                createdAt: Now - 86400, lastPlayedAt: Now, endingsSeen: 2);
        }

        // A wall built and a crop planted and watered, as SaveTests does.
        static byte[] WorldOfToday()
        {
            var host = Host();
            var world = host.World;
            var player = world.AddPlayer("모험가", null);
            var stone = Gear.Data.FindMaterial("stone");
            var spore = Gear.Data.FindMaterial("mushroom_spore");
            player.Inventory.AddMaterial(stone);
            player.Inventory.AddMaterial(spore);
            Assert.IsTrue(world.Plant(player.Id, Tiles.Shipped.CropFrom(spore)));
            player.Inventory.AddMaterial(Gear.Data.FindMaterial(World.WateringCan));
            Assert.IsTrue(world.Water(player.Id));
            world.MovePlayer(player.Id, player.Position, new Vec2(0, 1), 1);
            Assert.IsTrue(world.PlaceTile(player.Id, stone));
            for (int i = 0; i < World.TicksPerSecond * 10; i++) world.Step();
            return host.SaveWorld(Now);
        }
    }
}
