using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // The pyromancer's rules (W1, Docs/ClassW1/pyromancer.md): burn stacks while one plays, 점화 sets them off, 연소
    // passes them on, burning ground strikes over its time, 유성우 rains on a spread.
    public class PyromancerTests
    {
        static readonly ClassDefinition Pyromancer = Classes.Shipped.Find("fire_mage");
        static readonly MonsterDefinition Dummy = Monsters.Dummy;

        static World Room(int size = 30) =>
            new World(Maps.Room(size), TileMap.Center(size / 2, size / 2), Monsters.Shipped, 1, new WorldConfig { EnemyTarget = 0 }, Gear.Data);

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

        // A pyromancer who knows every skill, with these first in the slots (the rest filled), ready.
        static Player PyromancerWith(World world, params string[] ids)
        {
            var player = world.AddPlayer("a", Gear.Wearing("mithril_sword"), Pyromancer);
            player.Experience = Leveling.TotalFor(40);
            World.TeachAll(player, 1);
            var natural = ClassRules.AllSkillsFor(player.Classes);
            var order = ids.Select(id => natural.FindIndex(s => s.Id == id)).ToList();
            order.AddRange(Enumerable.Range(0, natural.Count).Where(i => !order.Contains(i)).Take(ClassRules.SkillSlots - order.Count));
            player.ChangeKit(player.Classes, order);
            foreach (var skill in player.Skills) player.ClearCooldown(skill);
            player.Mana = 1000;
            return player;
        }

        static void Use(World world, Player player, string id, Vec2 aim = default)
        {
            int slot = player.Skills.ToList().FindIndex(s => s.Id == id);
            Assert.That(slot, Is.GreaterThanOrEqualTo(0), id + " in a slot");
            player.ClearCooldown(player.Skills[slot]);
            player.Mana = 1000;
            Assert.IsTrue(world.UseSkill(player.Id, slot, aim), id);
        }

        [Test]
        public void TheSheetHasElevenSkillsAndRainOfMeteors()
        {
            Assert.AreEqual("화염술사", Pyromancer.Name);
            Assert.AreEqual(ClassMechanics.BurnStack, Pyromancer.Mechanic);
            Assert.AreEqual(11, ClassRules.AllSkillsFor(new[] { Pyromancer }).Count);
            var shower = Classes.Skill("meteor_shower");
            Assert.IsTrue(shower.IsUltimate);
            Assert.AreEqual(SkillKind.Zone, shower.Kind);
            Assert.AreEqual(5, shower.Stacks);
            Assert.AreEqual(5, shower.Area, 0.01f);
            Assert.AreEqual(SkillRuleNames.Ignite, Classes.Skill("ignite").Rule);
            Assert.AreEqual(SkillRuleNames.Combust, Classes.Skill("combustion").Rule);
            Assert.AreEqual(3, Classes.Skill("inferno").Stacks);
            Assert.IsTrue(Classes.Skill("flame_shield").Defensive);
        }

        [Test]
        public void FireStacksUpToFiveAndBurnsAStackAtATime()
        {
            var world = Room();
            var player = PyromancerWith(world, "fire_ring", "inferno");
            var dummy = world.SpawnEnemy(Dummy, player.Position + new Vec2(0, -1));

            Use(world, player, "fire_ring");
            Assert.AreEqual(1, dummy.Afflictions.BurnStacks);
            Assert.AreEqual(1, player.MechanicValue, "the bar shows the stacks of what it struck");
            float one = dummy.Afflictions.BurnPerTick;
            Assert.That(one, Is.GreaterThan(0));
            Use(world, player, "fire_ring");
            Assert.AreEqual(2, dummy.Afflictions.BurnStacks);
            Assert.AreEqual(one * 2, dummy.Afflictions.BurnPerTick, one * 0.01f);
            Use(world, player, "inferno");
            Assert.AreEqual(Afflictions.MaxStacks, dummy.Afflictions.BurnStacks, "inferno adds three, five at most");

            Run(world, World.StackSeconds + 0.1f);
            Assert.AreEqual(0, dummy.Afflictions.BurnStacks, "they go out with the burn");
            Assert.IsFalse(dummy.Afflictions.Burning);
        }

        [Test]
        public void WithoutAPyromancerFireBurnsAsBeforeAndWithOneAnyonesFireStacks()
        {
            const string classes = "id,name,description,passive,weapon\nk,기사,,,melee\n";
            const string skills = "id,name,class,kind,tags,damage,cooldown,radius,speed,range,duration,modifiers,grants,description,level\n"
                + "k1,k1,k,nova,fire,50,1,2,,,,,,,1\n";
            var data = ClassSheet.Parse(classes, skills);
            Assert.IsTrue(data.Success, string.Join("\n", data.Errors));

            var world = Room();
            var knight = world.AddPlayer("k", Gear.Wearing("mithril_sword"), data.Classes[0]);
            World.TeachAll(knight, 1);
            var dummy = world.SpawnEnemy(Dummy, knight.Position + new Vec2(0, -1));
            Assert.IsTrue(world.UseSkill(knight.Id, 0, default));
            Assert.IsTrue(dummy.Afflictions.Burning);
            Assert.AreEqual(0, dummy.Afflictions.BurnStacks, "no pyromancer, no stacks");

            Run(world, 3.5f);
            world.AddPlayer("a", null, Pyromancer);
            knight.ClearCooldown(knight.Skills[0]);
            Assert.IsTrue(world.UseSkill(knight.Id, 0, default));
            Assert.AreEqual(1, dummy.Afflictions.BurnStacks, "a pyromancer plays: the knight's fire stacks too");
        }

        [Test]
        public void IgniteSetsOffOnlyWhatHasStacks()
        {
            var world = Room();
            var player = PyromancerWith(world, "fire_ring", "inferno", "ignite");
            var lit = world.SpawnEnemy(Dummy, player.Position + new Vec2(0, -1));
            var cold = world.SpawnEnemy(Dummy, player.Position + new Vec2(4, 0));
            Use(world, player, "fire_ring");
            Use(world, player, "inferno");
            world.TakeEvents();
            Assert.AreEqual(4, lit.Afflictions.BurnStacks);
            Assert.AreEqual(0, cold.Afflictions.BurnStacks);

            Use(world, player, "ignite");
            var hits = world.TakeEvents().Where(e => e.Type == SimEventType.Hit && e.Cause == 3).ToList();
            Assert.IsTrue(hits.Any(e => e.Target == lit.Id), "the lit one is set off");
            Assert.IsFalse(hits.Any(e => e.Target == cold.Id), "no stacks, no blow");
            Assert.AreEqual(0, lit.Afflictions.BurnStacks, "its stacks are gone");
            Assert.AreEqual(0, player.MechanicValue);
        }

        [Test]
        public void CombustionPassesTheStacksAround()
        {
            var world = Room();
            var player = PyromancerWith(world, "fire_ring", "inferno", "combustion");
            var near = world.SpawnEnemy(Dummy, player.Position + new Vec2(0, -1));
            Use(world, player, "inferno");
            var far = world.SpawnEnemy(Dummy, near.Position + new Vec2(3, 0));
            Assert.AreEqual(3, near.Afflictions.BurnStacks);
            Assert.AreEqual(0, far.Afflictions.BurnStacks);

            Use(world, player, "combustion");
            Assert.AreEqual(4, near.Afflictions.BurnStacks, "its own stay, and the blow adds one");
            Assert.AreEqual(4, far.Afflictions.BurnStacks, "passed on");
        }

        [Test]
        public void BurningGroundStrikesEveryHalfSecondWhereItIsAimed()
        {
            var world = Room();
            var player = PyromancerWith(world, "burning_ground");
            var dummy = world.SpawnEnemy(Dummy, player.Position + new Vec2(5, 0));
            var skill = Classes.Skill("burning_ground");
            Use(world, player, "burning_ground", new Vec2(5, 0));
            Assert.AreEqual(1, world.ZoneCount);
            var events = Run(world, skill.Duration + 0.2f);
            var hits = events.Where(e => e.Type == SimEventType.Hit && e.Target == dummy.Id && e.Cause == 1).ToList();
            Assert.AreEqual((int)(skill.Duration / World.ZoneBeat), hits.Count, "a strike a beat");
            Assert.AreEqual(hits.Count, events.Count(e => e.Type == SimEventType.Burst && e.Source == player.Id && e.Amount == 0), "each drawn");
            Assert.AreEqual(0, world.ZoneCount, "gone when its time is out");
        }

        [Test]
        public void AZoneAimedTooFarBurnsAtItsRange()
        {
            var world = Room(40);
            var player = PyromancerWith(world, "fire_pillar");
            var skill = Classes.Skill("fire_pillar");
            var dummy = world.SpawnEnemy(Dummy, player.Position + new Vec2(skill.Range, 0));
            Use(world, player, "fire_pillar", new Vec2(30, 0));
            var hits = Run(world, skill.Duration).Where(e => e.Type == SimEventType.Hit && e.Target == dummy.Id).ToList();
            Assert.That(hits.Count, Is.GreaterThan(0), "it stops at its range");
        }

        [Test]
        public void RainOfMeteorsFillsTheStacks()
        {
            var world = Room(40);
            var player = world.AddPlayer("a", Gear.Wearing("mithril_sword"), Pyromancer);
            var shower = Classes.Skill("meteor_shower");
            player.Experience = Leveling.TotalFor(shower.Level);
            Assert.IsTrue(world.LearnSkill(player.Id, shower), "learned at its level");
            player.Mana = 1000;
            var dummy = world.SpawnEnemy(Dummy, player.Position + new Vec2(6, 0));
            Assert.IsTrue(world.UseUltimate(player.Id, new Vec2(6, 0)));
            var events = Run(world, shower.Duration + 0.2f);
            Assert.AreEqual(12, events.Count(e => e.Type == SimEventType.Burst && e.Source == player.Id && e.Amount == ClassRules.UltimateSlot), "twelve meteors");
            Assert.IsTrue(events.Any(e => e.Type == SimEventType.Hit && e.Target == dummy.Id && e.Cause == ClassRules.UltimateSlot + 1));
            Assert.AreEqual(0, world.ZoneCount);
        }
    }
}
