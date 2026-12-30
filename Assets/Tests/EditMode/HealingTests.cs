using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    public class HealingTests
    {
        static readonly ConsumableDefinition Potion = Gear.Data.FindConsumable("healing_potion");
        // Hits once for 40 a moment after noticing someone, then rests for half a minute; one swing kills it.
        static readonly MonsterData Pebbles = MonsterSheet.Parse(Monsters.Header + "pebble,조약돌,1,1,40,0,1,0.3,8,0.5,0.1,30,1\n");

        static World Room(MonsterData monsters) =>
            new World(Maps.Room(14), TileMap.Center(7, 7), monsters, 1, new WorldConfig { EnemyTarget = 0 }, Gear.Data);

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

        // A player with a sword and 60 of their 100 health, the pebble that hit them already gone.
        static Player Hurt(World world)
        {
            var player = world.AddPlayer("a", Gear.Wearing("copper_sword"));
            world.SpawnEnemy(Pebbles.Monsters[0], player.Position + new Vec2(0.9f, 0));
            Run(world, 0.5f);
            Assert.AreEqual(60, player.Health, 0.01f);

            world.MovePlayer(player.Id, player.Position, new Vec2(1, 0), 1);
            world.SetAttacking(player.Id, true);
            Run(world, World.TickSeconds);
            world.SetAttacking(player.Id, false);
            Assert.IsEmpty(world.Enemies.Where(e => !e.IsDead));
            return player;
        }

        [Test]
        // 2026-11-25 (Docs/Difficulty.md): two fifths at once-ish against hits of a fifth and more, and a longer wait.
        public void ShippedPotionHealsTwoFifthsInASecond()
        {
            Assert.AreEqual(40, Potion.Heal);
            Assert.AreEqual(1, Potion.Seconds, 0.001f);
            Assert.AreEqual(12, Potion.Cooldown, 0.001f);
        }

        [Test]
        public void ConsumableSheetErrorsNameTheRow()
        {
            var data = TestLoot.Parse(consumables:
                "id,name,level,heal,seconds,cooldown,weight,description\n" +
                "weak,맹물,1,0,1,5,1,\n" +
                "rush,조급한 물약,1,10,1,0,1,\n");

            TestLoot.AssertError(data, "consumables.csv 2행", "heal은 1~100");
            TestLoot.AssertError(data, "consumables.csv 3행", "cooldown은 0보다");
            Assert.IsEmpty(TestLoot.Parse().Consumables, "no sheet, no consumables");
            Assert.IsTrue(TestLoot.Parse().Success);
        }

        // Rest is slower since 묶음 4c (Docs/WorldRework.md 탐험에서 얻는 회복): eight seconds unhurt, then 1.5% a second,
        // so camps, shrines and potions matter.
        [Test]
        public void RestingHealsOnceUnhurtForEightSeconds()
        {
            var world = Room(Pebbles);
            Assert.IsFalse(world.QuickRest, "slow rest unless the host chose otherwise");
            var player = Hurt(world);

            Run(world, 7);
            Assert.AreEqual(60, player.Health, 0.01f, "still within eight seconds of the hit");

            Run(world, 3);
            // About two and a half seconds of resting at 1.5% of 100 a second.
            Assert.That(player.Health, Is.InRange(62.5f, 64.5f));
        }

        // The host's menu choice brings back the rest of before (Settings.QuickRest): six seconds, then 3% a second;
        // it may change as the world runs.
        [Test]
        public void QuickRestHealsAsBeforeAndMayBeTurnedOnInAWorld()
        {
            var world = new World(Maps.Room(14), TileMap.Center(7, 7), Pebbles, 1, new WorldConfig { EnemyTarget = 0, QuickRest = true }, Gear.Data);
            Assert.IsTrue(world.QuickRest);
            var player = Hurt(world);
            Run(world, 5);
            Assert.AreEqual(60, player.Health, 0.01f, "still within six seconds of the hit");
            Run(world, 3);
            Assert.That(player.Health, Is.InRange(66f, 69f));

            var later = Room(Pebbles);
            var other = Hurt(later);
            later.QuickRest = true;
            Run(later, 8);
            Assert.That(other.Health, Is.InRange(66f, 69f), "turned on in a running world, rest goes as before");
            Assert.AreEqual(3f, World.QuickRestHealPercent);
            Assert.AreEqual(1.5f, World.RestHealPercent);
            Assert.AreEqual(8f, World.RestDelaySeconds);
        }

        [Test]
        public void PotionsHealOverTimeThenEveryConsumableWaits()
        {
            var world = Room(Pebbles);
            var player = Hurt(world);
            player.Inventory.AddConsumable(Potion, 2);

            Assert.IsTrue(world.UseConsumable(player.Id, Potion));
            var healed = world.TakeEvents().Single(e => e.Type == SimEventType.Healed);
            Assert.AreEqual(World.PotionHealed, healed.Target, "the screen drinks it");
            Assert.AreEqual(40, healed.Amount);
            Assert.AreEqual(1, player.Inventory.CountOf(Potion));

            Run(world, 0.5f);
            Assert.AreEqual(80, player.Health, 0.7f, "half of it after half a second");
            Run(world, 0.5f);
            Assert.AreEqual(100, player.Health, 0.01f);
            Assert.Greater(player.ConsumableCooldown, World.Ticks(10), "every consumable waits");
            Assert.IsFalse(world.UseConsumable(player.Id, Potion), "still waiting");

            Run(world, 11);
            Assert.AreEqual(0, player.ConsumableCooldown);
            Assert.IsFalse(world.UseConsumable(player.Id, Potion), "nothing to heal");
            Assert.AreEqual(1, player.Inventory.CountOf(Potion));
        }

        [Test]
        public void MonstersDropPotionsThatGoIntoTheBag()
        {
            var jars = MonsterSheet.Parse(Monsters.Header.Replace("weight\n", "weight,potion_chance\n") + "jar,항아리,1,1,0,0,1,0.3,0,0.5,0.5,1,1,100\n");
            var world = Room(jars);
            var player = world.AddPlayer("a", Gear.Wearing("copper_sword"));
            world.SpawnEnemy(jars.Monsters[0], player.Position + new Vec2(0.9f, 0));
            world.MovePlayer(player.Id, player.Position, new Vec2(1, 0), 1);

            world.SetAttacking(player.Id, true);
            var events = Run(world, World.TickSeconds);
            world.SetAttacking(player.Id, false);
            // It may land within reach and be picked up the same tick; otherwise walk over to it.
            foreach (var drop in world.GroundLoot.ToList())
            {
                Assert.AreSame(Potion, drop.Consumable);
                world.MovePlayer(player.Id, drop.Position, new Vec2(1, 0), 10);
                events.AddRange(Run(world, World.TickSeconds));
            }

            Assert.AreEqual(1, player.Inventory.CountOf(Potion));
            Assert.IsEmpty(world.GroundLoot);
            Assert.IsTrue(events.Any(e => e.Type == SimEventType.Pickup && e.Source == player.Id));
        }
    }
}
