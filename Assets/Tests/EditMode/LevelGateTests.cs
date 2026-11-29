using System;
using System.Linq;
using NUnit.Framework;
using Game.Core;

namespace Game.Core.Tests
{
    // Boss gates (Docs/LevelCurve.md XP2): the level cap before the next gate's boss, the sealed experience and its
    // release, the gates of a character from before them, and the save.
    public class LevelGateTests
    {
        static World Room()
        {
            var world = new World(Maps.Room(14), TileMap.Center(7, 7), Monsters.Shipped, 1, new WorldConfig { EnemyTarget = 0 }, Gear.Data);
            world.KnowBosses(LevelGates.All.Select(g => g.Boss));
            return world;
        }

        [Test]
        public void ExperiencePastTheCapIsSealedUpToALevelAndComesInAtTheGate()
        {
            var world = Room();
            var player = world.AddPlayer("a", null);
            Assert.AreEqual(0, world.NextGate(player), "the warden first");
            Assert.AreEqual(6, world.LevelCap(player), "its level and three");
            world.GainExperience(player, Leveling.TotalFor(30));
            Assert.AreEqual(6, player.Level);
            Assert.AreEqual(Leveling.TotalFor(6), player.Experience);
            Assert.AreEqual(LevelGates.SealLimit(6), player.SealedExperience, "one level's worth, the rest lost");

            world.Step();
            world.PassGate(player, "cave_warden");
            Assert.AreEqual(7, player.Level, "the seal comes in at once");
            Assert.AreEqual(0, player.SealedExperience);
            Assert.AreEqual(15, world.LevelCap(player), "the queen next (12 + 3): the antlion is no gate");
            Assert.AreEqual(LevelGates.IndexOf("crystal_queen"), world.NextGate(player));

            // Passing a later gate passes the ones before it.
            world.PassGate(player, "lava_titan");
            Assert.AreEqual(35, world.LevelCap(player), "the void lord next");
            world.PassGate(player, "cave_warden");
            Assert.AreEqual(LevelGates.IndexOf("lava_titan"), player.GatePassed, "never back");
        }

        [Test]
        public void AGateWhoseBossTheWorldLacksIsPassedOverAndNoSheetMeansNoCap()
        {
            var world = new World(Maps.Room(14), TileMap.Center(7, 7), Monsters.Shipped, 1, new WorldConfig { EnemyTarget = 0 }, Gear.Data);
            var free = world.AddPlayer("free", null);
            world.GainExperience(free, Leveling.TotalFor(20));
            Assert.AreEqual(20, free.Level, "no bosses known: no gates");
            Assert.AreEqual(0, free.SealedExperience);

            world.KnowBosses(new[] { "cave_warden", "void_lord" });
            var player = world.AddPlayer("b", null);
            world.PassGate(player, "cave_warden");
            Assert.AreEqual(35, world.LevelCap(player), "the bosses between are not in this world");
            world.PassGate(player, "void_lord");
            Assert.AreEqual(-1, world.NextGate(player));
            Assert.AreEqual(Leveling.MaxLevel, world.LevelCap(player), "the endgame's bosses are not made yet");
        }

        [Test]
        public void ACharacterFromBeforeGatesIsPastTheGatesItsLevelAndBossesAre()
        {
            Assert.AreEqual(-1, LevelGates.PassedFor(6, null, null), "at the warden's cap: not past it");
            Assert.AreEqual(0, LevelGates.PassedFor(7, null, null));
            Assert.AreEqual(LevelGates.IndexOf("lava_titan"), LevelGates.PassedFor(30, null, null), "past 26, not 35");
            Assert.AreEqual(LevelGates.IndexOf("crystal_queen"), LevelGates.PassedFor(5, b => b == "crystal_queen", null), "a felled boss");

            var world = Room();
            var player = world.AddPlayer("old", null);
            world.GainExperience(player, Leveling.TotalFor(6));
            player.Records[(RecordKind.Boss, "mad_general")] = 1;
            world.RestoreGate(player, "", 0, fromBeforeGates: true);
            Assert.AreEqual(LevelGates.IndexOf("mad_general"), player.GatePassed);
            Assert.AreEqual(25, world.LevelCap(player), "the wraith next");
        }

        [Test]
        public void TheSaveKeepsTheGateAndTheSeal()
        {
            byte[] bytes = CharacterSave.Write(Gear.Wearing("copper_sword"), new Inventory(), Leveling.TotalFor(15), gatePassed: "crystal_queen", sealedExperience: 120);
            var save = CharacterSave.Read(bytes, Gear.Data);
            Assert.AreEqual(CharacterSave.FormatVersion, save.Version);
            Assert.AreEqual("crystal_queen", save.GatePassed);
            Assert.AreEqual(120, save.SealedExperience);

            var world = Room();
            var player = world.AddPlayer("c", null);
            world.GainExperience(player, Leveling.TotalFor(15));
            world.RestoreGate(player, save.GatePassed, save.SealedExperience, save.Version < CharacterSave.GateVersion);
            Assert.AreEqual(18, world.LevelCap(player), "Morg next");
            Assert.AreEqual(120, player.SealedExperience);
        }
    }
}
