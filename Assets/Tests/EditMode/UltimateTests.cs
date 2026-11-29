using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // The ultimate slot (Docs/ClassW0.md W0b): the learned ultimate goes in a slot of its own, with a long cooldown from
    // the sheet that runs while fallen too, a moment untouchable (guard) and an event the user's screen plays a cut-in
    // for. The warrior's earth_splitter is a stand-in to try the frame with until W1 brings the real ones.
    public class UltimateTests
    {
        static readonly ClassDefinition Warrior = Classes.Shipped.Find("warrior");
        static readonly ClassDefinition FireMage = Classes.Shipped.Find("fire_mage");
        static SkillDefinition Splitter => Classes.Skill("earth_splitter");

        static World Room(int size = 30) =>
            new World(Maps.Room(size), TileMap.Center(size / 2, size / 2), Monsters.Shipped, 1, new WorldConfig { EnemyTarget = 0 });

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

        static Player WarriorWithUltimate(World world)
        {
            var player = world.AddPlayer("a", null, Warrior);
            player.Experience = Leveling.TotalFor(Splitter.Level);
            Assert.IsTrue(world.LearnSkill(player.Id, Splitter), "learned at its level");
            return player;
        }

        [Test]
        public void TheSheetReadsTheGuardAndKeepsItToUltimates()
        {
            Assert.IsTrue(Splitter.IsUltimate);
            Assert.AreEqual(90, Splitter.Cooldown, 0.01f, "about ninety seconds, from the sheet");
            Assert.That(Splitter.Guard, Is.InRange(0.8f, 1.5f));
            Assert.IsFalse(ClassRules.AllSkillsFor(new[] { Warrior }).Contains(Splitter), "not one of the four slots'");

            const string classes = "id,name,description,passive,weapon\nk,기사,,,melee\n";
            const string header = "id,name,class,kind,tags,damage,cooldown,radius,speed,range,duration,modifiers,grants,description,level,ultimate,guard\n";
            const string first = "k1,k1,k,nova,fire,50,2,1,,,,,,,1,,\n";
            Assert.IsTrue(ClassSheet.Parse(classes, header + first + "u,u,k,nova,fire,50,90,1,,,,,,,20,yes,1\n").Success);
            Assert.IsFalse(ClassSheet.Parse(classes, header + first + "u,u,k,nova,fire,50,9,1,,,,,,,2,,1\n").Success, "guard only on an ultimate");
            Assert.IsFalse(ClassSheet.Parse(classes, header + first + "u,u,k,nova,fire,50,90,1,,,,,,,20,yes,5\n").Success, "guard past the most");
            Assert.IsFalse(ClassSheet.Parse(classes, header + first + "u,u,k,buff,,,90,,,,5,Damage+10%,,,20,yes,1\n").Success, "no buff ultimate");
        }

        [Test]
        public void TheLearnedUltimateGoesInItsOwnSlotReady()
        {
            var world = Room();
            var player = world.AddPlayer("a", null, Warrior, FireMage);
            Assert.IsNull(player.Ultimate, "none learned");
            Assert.IsFalse(world.UseUltimate(player.Id, new Vec2(1, 0)));

            player.Experience = Leveling.TotalFor(Splitter.Level - 1);
            Assert.IsFalse(world.LearnSkill(player.Id, Splitter), "waits for its level");
            player.Experience = Leveling.TotalFor(Splitter.Level);
            Assert.IsTrue(world.LearnSkill(player.Id, Splitter));
            Assert.AreSame(Splitter, player.Ultimate);
            Assert.AreEqual(0, player.UltimateCooldown, "ready at once");
            Assert.IsFalse(player.Skills.Contains(Splitter), "the four slots stay as they were");
        }

        [Test]
        public void UsingItStrikesStartsTheLongCooldownAndGuards()
        {
            var world = Room();
            var player = WarriorWithUltimate(world);
            var slime = world.SpawnEnemy(Monsters.Shipped.Find("slime"), player.Position + new Vec2(3, 0));
            world.TakeEvents();

            Assert.IsTrue(world.UseUltimate(player.Id, new Vec2(1, 0)));
            var events = world.TakeEvents();
            var used = events.Single(e => e.Type == SimEventType.UltimateUsed);
            Assert.AreEqual(player.Id, used.Source);
            Assert.AreSame(Splitter, Classes.Shipped.Skills[used.Target - 1]);
            Assert.IsTrue(events.Any(e => e.Type == SimEventType.SkillUsed && e.Amount == ClassRules.UltimateSlot), "its effect, drawn as a skill's");
            Assert.IsTrue(slime.IsDead || slime.Health < slime.MaxHealth, "the nova reaches past three tiles");
            Assert.IsTrue(events.Any(e => e.Type == SimEventType.Hit && e.Source == player.Id && e.Cause == ClassRules.UltimateSlot + 1), "its hits carry its slot");

            Assert.That(player.UltimateCooldown, Is.EqualTo(World.Ticks(90)).Within(1));
            Assert.IsFalse(world.UseUltimate(player.Id, new Vec2(1, 0)), "cooling down");
            Assert.AreEqual(Splitter.GuardTicks, player.GuardTicks);
            float health = player.Health;
            Assert.AreEqual(0, world.Hurt(player, 50), "blows pass through while guarded");
            Assert.AreEqual(health, player.Health);
            Run(world, Splitter.GuardTicks);
            Assert.IsFalse(player.Guarded);
            Assert.Greater(world.Hurt(player, 5), 0, "and land again after");
            Assert.AreEqual(1, player.Ultimates);
        }

        [Test]
        public void TheCooldownRunsWhileFallen()
        {
            var world = Room();
            var player = WarriorWithUltimate(world);
            Assert.IsTrue(world.UseUltimate(player.Id, Vec2.Zero));
            int before = player.UltimateCooldown;
            Run(world, player.GuardTicks + 1);
            world.Hurt(player, player.Health + 1000);
            Assert.IsTrue(player.IsDead);
            Assert.IsFalse(world.UseUltimate(player.Id, Vec2.Zero), "not while fallen");
            Run(world, 60);
            Assert.Less(player.UltimateCooldown, before - 60 - player.GuardTicks + 2, "it counts down all the same");
        }

        [Test]
        public void TheSnapshotAndTheCommandCarryTheSlot()
        {
            var self = new SelfState(0, new Vec2(10, 10), 100, 100, 5, ultimateCooldown: 1234, guardTicks: 12);
            var back = SnapshotMessage.Decode(new SnapshotMessage(1, self, new List<EntityState>(), new List<ProjectileState>(), new List<HazardState>(), new List<SimEvent>()).Encode());
            Assert.AreEqual(1234, back.Self.UltimateCooldown);
            Assert.AreEqual(12, back.Self.GuardTicks);
            var command = SkillCommandMessage.Decode(new SkillCommandMessage(SkillCommandMessage.Ultimate, new Vec2(1, 0)).Encode());
            Assert.AreEqual(SkillCommandMessage.Ultimate, command.Slot);
        }
    }
}
