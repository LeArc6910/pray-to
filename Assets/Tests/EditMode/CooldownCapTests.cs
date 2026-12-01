using NUnit.Framework;

namespace Game.Core.Tests
{
    // The cooldown rules of 2026-12-01 (Docs/SkillBalance.md, 대기 감소 상한과 방어 스킬): all that shortens a cooldown
    // together takes at most half off; a skill that keeps its user from dying never goes under its floor; a defensive
    // skill's cooldown starts once its effect is over.
    public class CooldownCapTests
    {
        const string ClassesCsv = "id,name,description,passive,weapon\nk,기사,,,melee\n";
        const string Header = "id,name,class,kind,tags,damage,cooldown,radius,speed,range,duration,modifiers,grants,description,level,defensive,min_cooldown\n";
        const string First = "k1,k1,k,nova,fire,50,10,1,,,,,,,1,,\n";

        static ClassData Parse(string rows) => ClassSheet.Parse(ClassesCsv, Header + First + rows);

        [Test]
        public void EverythingTogetherTakesAtMostHalfOff()
        {
            var data = Parse("");
            Assert.IsTrue(data.Success, string.Join("\n", data.Errors));
            var skill = data.Skills[0];
            int full = World.Ticks(10);
            Assert.AreEqual(full, SkillRules.CooldownTicks(skill, 1));
            // Rank 5 (−20%) and 25 recovery (÷1.25): 0.64, under the cap.
            Assert.AreEqual((int)System.Math.Round(full * 0.8f / 1.25f), SkillRules.CooldownTicks(skill, 5, 25));
            // Rank 5, 100 recovery and a haste crystal (×0.5): 0.2 alone, but never under half.
            Assert.AreEqual(full / 2, SkillRules.CooldownTicks(skill, 5, 100, 0.5f));
            Assert.AreEqual(full / 2, SkillRules.CooldownTicks(skill, SkillRules.MaxPower, 1000, 0.1f));
        }

        [Test]
        public void ASkillThatKeepsItsUserAliveHasAFloor()
        {
            var data = Parse("last,최후의 저항,k,buff,,,68,,,,10,Armor+10%,,,1,yes,60\n");
            Assert.IsTrue(data.Success, string.Join("\n", data.Errors));
            var skill = data.Skills[1];
            Assert.IsTrue(skill.Defensive);
            Assert.AreEqual(60, skill.MinCooldown, 0.001f);
            Assert.AreEqual(World.Ticks(60), SkillRules.CooldownTicks(skill, 5, 100, 0.5f), "half of 68 is 34, but 60 is the floor");
            Assert.AreEqual(World.Ticks(68), SkillRules.CooldownTicks(skill, 1));
            Assert.IsFalse(Parse("x,x,k,nova,fire,50,10,1,,,,,,,1,,20\n").Success, "a floor past the cooldown");
            Assert.IsFalse(Parse("x,x,k,nova,fire,50,10,1,,,,,,,1,yes,\n").Success, "defensive needs a duration");
        }

        [Test]
        public void ADefensiveSkillsCooldownWaitsForItsEffect()
        {
            var data = Parse("skin,강철 피부,k,buff,,,30,,,,8,Armor+50%,,,1,yes,\n");
            var skill = data.Skills[1];
            Assert.AreEqual(World.Ticks(38), SkillRules.WaitTicks(skill, World.Ticks(30), World.Ticks(8)));
            Assert.AreEqual(World.Ticks(30), SkillRules.WaitTicks(data.Skills[0], World.Ticks(30), World.Ticks(8)), "not a defensive one");

            var world = new World(Maps.Room(20), TileMap.Center(10, 10), Monsters.Shipped, 1, new WorldConfig { EnemyTarget = 0 });
            var player = world.AddPlayer("a", null, data.Classes[0]);
            World.TeachAll(player, 1);
            int slot = System.Linq.Enumerable.ToList(player.Skills).IndexOf(skill);
            Assert.That(slot, Is.GreaterThanOrEqualTo(0));
            Assert.IsTrue(world.UseSkill(player.Id, slot, default));
            Assert.AreEqual(player.DurationFor(skill) + player.CooldownFor(skill), player.CooldownTicks(slot), "the buff's time, then its cooldown");
        }
    }
}
