using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // The player's resistances (Docs/ElementRework.md 4.1).
    public class ResistTests
    {
        static readonly LootData Loot = Gear.Data;

        static World Room(int size = 30) =>
            new World(Maps.Room(size), TileMap.Center(size / 2, size / 2), Monsters.Shipped, 1, new WorldConfig { EnemyTarget = 0 }, Loot);

        static ConsumableDefinition Tonic(SkillTag element) => Loot.FindConsumable(element.ToString().ToLowerInvariant() + "_tonic");

        static void Drink(World world, Player player, ConsumableDefinition what)
        {
            player.Inventory.AddConsumable(what);
            player.ConsumableCooldown = 0;
            Assert.IsTrue(world.UseConsumable(player.Id, what), what.Id);
        }

        static List<Modifier> Resist(int percent, SkillTag element = SkillTag.None) =>
            new List<Modifier> { new Modifier(StatType.Resistance, ModifierKind.Flat, percent, element) };

        [Test]
        public void ResistancesAddUpByElementAndStopAtTheCap()
        {
            var both = PlayerStats.From(new Equipment(), pet: Resist(8).Concat(Resist(15, SkillTag.Fire)));
            Assert.AreEqual(23, both.ResistFor(SkillTag.Fire), "the element's own and the one to all");
            Assert.AreEqual(8, both.ResistFor(SkillTag.Dark));
            Assert.AreEqual(0.77f, both.ResistShare(SkillTag.Fire), 0.0001f);

            var full = PlayerStats.From(new Equipment(), pet: Resist(90, SkillTag.Cold));
            Assert.AreEqual(PlayerStats.ResistCap, full.ResistFor(SkillTag.Cold));
            Assert.AreEqual(0.5f, full.ResistShare(SkillTag.Cold), 0.0001f);
            Assert.AreEqual(0.75f, full.ResistShare(SkillTag.Cold, ultimate: true), 0.0001f, "an ultimate counts half of it");
            foreach (var element in World.ElementOrder.Where(e => e != SkillTag.Cold)) Assert.AreEqual(0, full.ResistFor(element));
        }

        [Test]
        public void AMonstersElementIsCutByThePlayersResistanceToIt()
        {
            int Blow(SkillTag drink, string monster)
            {
                var world = Room();
                var player = world.AddPlayer("a", Gear.Wearing("copper_sword"));
                if (drink != SkillTag.None) Drink(world, player, Tonic(drink));
                var enemy = world.SpawnEnemy(Monsters.Shipped.Find(monster), player.Position + new Vec2(5, 0));
                return world.Hurt(player, enemy, 60);
            }

            Assert.AreEqual(SkillTag.Cold, Monsters.Shipped.Find("ice_slime").Element);
            int plain = Blow(SkillTag.None, "ice_slime");
            Assert.AreEqual(plain * 0.85f, Blow(SkillTag.Cold, "ice_slime"), 1f);
            Assert.AreEqual(plain, Blow(SkillTag.Fire, "ice_slime"), "another element's resistance does nothing");
            Assert.AreEqual(Blow(SkillTag.None, "slime"), Blow(SkillTag.Cold, "slime"), "nor does one against a plain blow");
        }

        [Test]
        public void ABossesUltimateCountsHalfTheResistance()
        {
            int ultimates = 0;
            foreach (var boss in Bosses.Shipped.Bosses.Where(b => b.Element != SkillTag.None))
            {
                var tonic = Tonic(boss.Element);
                foreach (var (attack, i) in boss.Attacks.Select((a, n) => (a, n)))
                {
                    bool half = DamageBands.KindOf(attack) is HitKind.Ultimate or HitKind.Doom;
                    if (half) ultimates++;
                    int Blow(bool drink)
                    {
                        var world = new World(Maps.Room(40), TileMap.Center(20, 20), Monsters.Shipped, 1, new WorldConfig { EnemyTarget = 0 }, Loot);
                        var player = world.AddPlayer("a", Gear.Wearing("copper_sword"));
                        if (drink) Drink(world, player, tonic);
                        return world.Hurt(player, world.PlaceBoss(boss, player.Position + new Vec2(8, 0), 10), i + 1, 80);
                    }
                    Assert.AreEqual(Blow(false) * (half ? 0.925f : 0.85f), Blow(true), 1f, boss.Id + " " + attack.Name);
                }
            }
            Assert.Greater(ultimates, 0);
        }

        [Test]
        public void LavaBurnsLessThroughFireResistance()
        {
            float Lost(bool drink)
            {
                var world = Room();
                var player = world.AddPlayer("a", null);
                if (drink) Drink(world, player, Tonic(SkillTag.Fire));
                world.Map[TileMap.Cell(player.Position.X), TileMap.Cell(player.Position.Y)] = TileType.Lava;
                world.Step();
                return player.Afflictions.BurnPerTick;
            }
            float plain = Lost(false);
            Assert.Greater(plain, 0);
            Assert.AreEqual(plain * 0.85f, Lost(true), 0.0001f);
        }

        [Test]
        public void AResistancePotionGoesWithAFoodAndEndsInItsTime()
        {
            var world = Room();
            var player = world.AddPlayer("a", Gear.Wearing("copper_sword"));
            var stew = Loot.FindConsumable("rainbow_stew");
            Drink(world, player, stew);
            Assert.AreEqual(8, player.Stats.ResistFor(SkillTag.Holy));
            Drink(world, player, Tonic(SkillTag.Fire));
            Assert.AreSame(stew, player.Food, "the food stays");
            Assert.AreEqual(23, player.Stats.ResistFor(SkillTag.Fire));
            Drink(world, player, Tonic(SkillTag.Cold));
            Assert.AreEqual(8, player.Stats.ResistFor(SkillTag.Fire), "the last potion drunk is the one that counts");
            Assert.AreEqual(23, player.Stats.ResistFor(SkillTag.Cold));

            for (int i = 0; i < Tonic(SkillTag.Cold).BuffTicks; i++) world.Step();
            Assert.IsNull(player.Tonic);
            Assert.AreSame(stew, player.Food);
            Assert.AreEqual(8, player.Stats.ResistFor(SkillTag.Cold));
        }

        [Test]
        public void TheSheetsGiveEveryElementItsResistances()
        {
            var tree = Classes.Shipped.Passives.Where(p => p.Modifiers.Any(m => m.Stat == StatType.Resistance)).ToList();
            Assert.AreEqual(6, tree.Count);
            foreach (var element in World.ElementOrder)
            {
                Assert.IsTrue(Tonic(element).IsTonic);
                Assert.IsFalse(Tonic(element).IsFood);
                Assert.IsTrue(People.Shipped.Shop.Any(s => s.Consumable?.Id == Tonic(element).Id && s.Npc.Id == "alchemist" && s.Buy > 0), element + " potion at the alchemist's");
                Assert.IsTrue(Loot.Recipes.Any(r => r.Consumable == Tonic(element)), element + " potion is made");
                Assert.AreEqual(1, tree.Count(p => p.Modifiers.Any(m => m.Tags == element)), element + " on the tree");
                Assert.IsTrue(Loot.Affixes.Any(a => a.Tiers[0].Modifier.Stat == StatType.Resistance && a.Tiers[0].Modifier.Tags == element
                    && a.AllowedOn(ItemSlot.Chest) && a.AllowedOn(ItemSlot.Ring) && !a.AllowedOn(ItemSlot.Weapon)), element + " on gear");
                Assert.IsTrue(Loot.Sets.Any(s => s.AllBonuses.Any(b => b.Modifiers.Any(m => m.Stat == StatType.Resistance && m.Tags == element))), element + " in a set");
            }
            foreach (var (rune, element) in new[] { ("ember", SkillTag.Fire), ("frost", SkillTag.Cold), ("spark", SkillTag.Lightning) })
                Assert.IsTrue(Loot.FindRune(rune).ModifiersFor(SlotCategory.Armor).Any(m => m.Stat == StatType.Resistance && m.Tags == element), rune);
        }

        [Test]
        public void TheFullSuitCannotPassTheCapAndStaysReachable()
        {
            // Ten pieces' best suffixes of one element would pass the cap by far: the cap is what holds them.
            var best = Loot.Affixes.Where(a => a.Tiers[0].Modifier.Stat == StatType.Resistance && a.Tiers[0].Modifier.Tags == SkillTag.Fire).Single().Tiers.Last();
            Assert.Greater(best.Modifier.Max * 4, PlayerStats.ResistCap);
            Assert.Less(best.Modifier.Max, PlayerStats.ResistCap / 2, "one piece alone is never half the way and more");
        }
    }
}
