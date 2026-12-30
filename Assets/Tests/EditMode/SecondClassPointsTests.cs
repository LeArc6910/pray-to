using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // Only the first class's own rule is on, with one count of points (Player.MechanicValue). A second class's skills
    // neither read those points as their own nor spend them (World.PointsOf, Docs/Classes.md 고유 장치).
    public class SecondClassPointsTests
    {
        static readonly MonsterDefinition Dummy = Monsters.Dummy;
        static readonly Vec2 East = new Vec2(1, 0);

        static ClassDefinition Class(string id) => Classes.Shipped.Find(id);

        static World Room(int size = 30) =>
            new World(Maps.Room(size), TileMap.Center(size / 2, size / 2), Monsters.Shipped, 1, new WorldConfig { EnemyTarget = 0 }, Gear.Data);

        // What is used first for a skill that needs it: out of hiding, or in a druid's form.
        static readonly Dictionary<string, string> First = new Dictionary<string, string>
        {
            ["assassinate"] = "stealth", ["claw"] = "wolf_form", ["pack_howl"] = "wolf_form", ["pack_hunt"] = "wolf_form",
            ["maul"] = "bear_form", ["thick_hide"] = "bear_form",
            ["move_turrets"] = "gun_turret", ["detonate"] = "gun_turret", ["catalyst"] = "acid_flask",
        };

        // A player of the two classes with that skill, taught everything, and what the first class's rule holds.
        static Player With(World world, string first, string second, SkillDefinition skill, int points)
        {
            var player = world.AddPlayer("a", Gear.Wearing(Weapon(skill.Class)), Class(first), Class(second));
            player.Experience = Leveling.TotalFor(60);
            World.TeachAll(player, SkillRules.MaxRank);
            var natural = ClassRules.AllSkillsFor(player.Classes);
            if (skill.IsUltimate)
            {
                foreach (var other in natural.Where(s => s.IsUltimate)) player.SkillRanks.Remove(other);
                player.SkillRanks[skill] = 1;
                player.RefreshStats();
            }
            else
            {
                // The skill in the first slot, and others in the rest: an order that leaves slots empty is not taken.
                var order = new List<int> { natural.IndexOf(skill) };
                if (First.TryGetValue(skill.Id, out var before)) order.Add(natural.FindIndex(s => s.Id == before));
                order.AddRange(Enumerable.Range(0, natural.Count).Where(i => !order.Contains(i) && !natural[i].IsPassive && !natural[i].IsUltimate)
                    .Take(ClassRules.SkillSlots - order.Count));
                player.ChangeKit(player.Classes, order);
            }
            foreach (var other in player.Skills) player.ClearCooldown(other);
            player.UltimateCooldown = 0;
            player.Mana = 100000;
            player.Facing = East;
            // Hurt, so that a mending shows.
            player.Health = Math.Max(1, player.Stats.MaxHealth / 4);
            player.MechanicValue = points;
            return player;
        }

        static string Weapon(ClassDefinition definition) =>
            definition.Weapon == SkillTag.Ranged ? "copper_bow" : definition.Weapon == SkillTag.Magic ? "copper_staff" : "copper_sword";

        static bool Use(World world, Player player, SkillDefinition skill) =>
            skill.IsUltimate ? world.UseUltimate(player.Id, East) : world.UseSkill(player.Id, player.Skills.ToList().IndexOf(skill), East);

        struct Outcome
        {
            public bool Used;
            public float Damage, Health, Shield;
            public int Points;
            public override string ToString() => $"used {Used}, damage {Damage}, health {Health}, shield {Shield}";
        }

        // One use of the skill with the dummy ahead, looked at a second later.
        static Outcome Try(string first, string second, SkillDefinition skill, int points)
        {
            var world = Room();
            var player = With(world, first, second, skill, points);
            var dummy = world.SpawnEnemy(Dummy, player.Position + East * 1.1f);
            dummy.MaxHealth = dummy.Health = 1e6f;
            if (First.TryGetValue(skill.Id, out var before)) Assert.IsTrue(Use(world, player, Classes.Skill(before)), $"{before} before {skill.Id}");
            // A flask's pool is there once it has landed.
            if (skill.Id == "catalyst")
            {
                for (int i = 0; i < World.Ticks(World.FlaskFlight) + 1; i++) world.Step();
                player.MechanicValue = points;
            }
            var outcome = new Outcome { Used = Use(world, player, skill), Points = player.MechanicValue };
            for (int i = 0; i < World.Ticks(1); i++)
            {
                world.Step();
                world.TakeEvents();
            }
            outcome.Damage = 1e6f - dummy.Health;
            outcome.Health = player.Health;
            outcome.Shield = player.HolyShield;
            return outcome;
        }

        // The ward points of a 결계술사 do nothing by themselves, and the souls of a 강령술사 neither: any difference between
        // none and many is the second class's skill reading them.
        static IEnumerable<string> Seconds => Classes.Shipped.Classes.Select(c => c.Id);

        [TestCaseSource(nameof(Seconds))]
        public void ASecondClassNeitherReadsNorSpendsTheFirstsPoints(string second)
        {
            string first = second == "warden" ? "necromancer" : "warden";
            int most = first == "warden" ? ClassMechanics.WardMax : ClassMechanics.SoulsMax;
            foreach (var skill in Class(second).Skills.Where(s => !s.IsPassive))
            {
                var none = Try(first, second, skill, 0);
                var many = Try(first, second, skill, most);
                Assert.IsTrue(many.Used, $"{skill.Name} is used");
                Assert.AreEqual(none.ToString(), many.ToString(), $"{skill.Name}: the same with none and {most} of the first class's points");
                Assert.AreEqual(most, many.Points, $"{skill.Name} spends none of the first class's");
                Assert.AreEqual(0, none.Points, $"{skill.Name} gives the first class none");
            }
        }

        // What costs its own class points stays usable to a second class, which has none to pay.
        [TestCase("berserker", "ignore_pain")]
        [TestCase("berserker", "last_stand")]
        [TestCase("warden", "raise_barrier")]
        [TestCase("chronomancer", "haste")]
        [TestCase("chronomancer", "rewind")]
        [TestCase("chronomancer", "time_leap")]
        [TestCase("chronomancer", "premonition")]
        [TestCase("chronomancer", "haste_field")]
        [TestCase("necromancer", "soul_drink")]
        [TestCase("necromancer", "raise_skeleton")]
        [TestCase("necromancer", "skeleton_mage")]
        [TestCase("necromancer", "bone_armor")]
        [TestCase("monk", "ki_burst")]
        public void ASkillThatCostsPointsIsUsedWithoutThem(string second, string id)
        {
            var skill = Class(second).Skills.First(s => s.Id == id);
            Assert.IsTrue(Try(second == "warden" ? "necromancer" : "warden", second, skill, 0).Used);
        }

        [Test]
        public void ADrawOfASecondClassSamuraiIsAnEmptySheaths()
        {
            var draw = Classes.Skill("iaido");
            float second = Try("necromancer", "samurai", draw, 5).Damage;
            // The same draw by one whose first class it is, with an empty sheath.
            Assert.AreEqual(Try("samurai", "necromancer", draw, 0).Damage, second, 1);
            Assert.Greater(Try("samurai", "necromancer", draw, 5).Damage, second * 2);
        }

        [Test]
        public void SoulDrinkAndBoneArmorOfASecondClassNecromancerHoldNoSoulsOfTheirOwn()
        {
            var drink = Classes.Skill("soul_drink");
            var armor = Classes.Skill("bone_armor");
            // Drinking takes a soul at the least: a second class's drinks as one.
            Assert.AreEqual(Try("necromancer", "samurai", drink, 1).Health, Try("samurai", "necromancer", drink, 5).Health, 1.5f);
            Assert.AreEqual(Try("necromancer", "samurai", armor, 0).Shield, Try("samurai", "necromancer", armor, 5).Shield, 1.5f);
            Assert.Greater(Try("necromancer", "samurai", armor, 5).Shield, Try("samurai", "necromancer", armor, 5).Shield + 5);
        }
    }
}
