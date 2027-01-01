using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    public class ElementTests
    {
        static readonly ClassDefinition FireMage = Classes.Shipped.Find("fire_mage");
        // A fire brand with no pyromancer about: the plain burn, not burn stacks (W1, Docs/ClassW1/README.md 답 1).
        static readonly ClassDefinition Brander = ClassSheet.Parse("id,name,description,passive,weapon\nbrander,불칼잡이,,,melee\n",
            "id,name,class,kind,tags,damage,cooldown,mana,radius,speed,range,duration,count,modifiers,grants,description,level\n" +
            "test_brand,불칼,brander,buff,fire,,24,22,,,,8,,,fire,,1\n").Classes[0];
        // The same of cold and of lightning.
        static ClassDefinition BranderOf(string id, string element) => ClassSheet.Parse("id,name,description,passive,weapon\nbrander,칼잡이,,,melee\n",
            "id,name,class,kind,tags,damage,cooldown,mana,radius,speed,range,duration,count,modifiers,grants,description,level\n" +
            $"{id},속성 칼,brander,buff,{element},,24,22,,,,8,,,{element},,1\n").Classes[0];
        static readonly ClassDefinition FrostBrander = BranderOf("test_frost", "cold");
        static readonly ClassDefinition StormBrander = BranderOf("test_storm", "lightning");
        static readonly ClassDefinition StormCaller = Classes.Shipped.Find("storm_caller");
        static readonly ClassDefinition Cryomancer = Classes.Shipped.Find("cryomancer");
        static readonly MonsterDefinition Dummy = Monsters.Dummy;
        static readonly MonsterDefinition Slime = Monsters.Shipped.Find("slime");
        static readonly MonsterDefinition IceSlime = Monsters.Shipped.Find("ice_slime");

        static World Room(int size = 30, MonsterData monsters = null) =>
            new World(Maps.Room(size), TileMap.Center(size / 2, size / 2), monsters ?? Monsters.Shipped, 1, new WorldConfig { EnemyTarget = 0 },
                Gear.Data);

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

        static int Slot(Player player, string skillId) => player.Skills.ToList().FindIndex(s => s.Id == skillId);

        // Every skill of the player's classes learned at rank 1, as a character that has spent its points would.
        static Player Learned(Player player)
        {
            World.TeachAll(player, 1);
            return player;
        }

        // One basic attack, then the button let go.
        static List<SimEvent> AttackOnce(World world, Player player)
        {
            world.SetAttacking(player.Id, true);
            world.Step();
            world.SetAttacking(player.Id, false);
            return world.TakeEvents();
        }

        [Test]
        public void FireBurnsForAShareOfTheHitOverThreeSeconds()
        {
            var world = Room();
            var player = Learned(world.AddPlayer("a", Gear.Wearing("mithril_sword"), Brander));
            var dummy = world.SpawnEnemy(Dummy, player.Position + new Vec2(0, -1));
            Assert.IsTrue(world.UseSkill(player.Id, Slot(player, "test_brand"), Vec2.Zero));

            var events = AttackOnce(world, player);
            int dealt = events.Single(e => e.Type == SimEventType.Hit && e.Target == dummy.Id).Amount;
            Assert.IsTrue(dummy.Afflictions.Burning);
            Assert.AreEqual(StatusBits.Burning, dummy.Afflictions.Bits);

            events = Run(world, World.BurnSeconds + 0.1f);
            var burns = events.Where(e => e.Type == SimEventType.Hit && e.Target == dummy.Id).ToList();
            Assert.That(burns.Count, Is.InRange(5, 7), "reported every half second");
            Assert.IsTrue(burns.All(e => e.Source == player.Id), "the burn is the player's");
            Assert.AreEqual(dealt * World.BurnShare, burns.Sum(e => e.Amount), 1);
            Assert.AreEqual(Dummy.Health - dealt - burns.Sum(e => e.Amount), dummy.Health, 1);
            Assert.IsFalse(dummy.Afflictions.Burning);
        }

        [Test]
        public void EachOfTheSixElementsHasItsNameItsStatAndItsPlaceInTheSheets()
        {
            CollectionAssert.AreEqual(new[] { "화염", "냉기", "번개", "독", "암흑", "신성" }, World.ElementOrder.Select(StatText.TagName));
            foreach (var element in World.ElementOrder)
            {
                Assert.AreEqual(element, World.ElementsFromBits(World.ElementBits(element | SkillTag.Magic)));
                var adds = System.Enum.GetValues(typeof(StatType)).Cast<StatType>().Single(s => World.ElementOfAdded(s) == element);
                Assert.AreEqual(StatText.TagName(element) + " 추가 피해", StatText.Name(adds));
                // A monster may strike with any of them.
                string word = element.ToString().ToLowerInvariant();
                var sheet = MonsterSheet.Parse(Monsters.Header.Replace("weight\n", "weight,element\n") + "odd,낯선것,1,30,0,0,1,0.4,0,0.5,0.5,1,1," + word + "\n");
                Assert.AreEqual(element, sheet.Find("odd").Element);
            }
            var wrong = MonsterSheet.Parse(Monsters.Header.Replace("weight\n", "weight,element\n") + "odd,낯선것,1,30,0,0,1,0.4,0,0.5,0.5,1,1,melee\n");
            Assert.IsTrue(wrong.Errors.Any(e => e.Contains("element")), string.Join("\n", wrong.Errors));
        }

        [Test]
        public void ABurnThatKillsCountsAsThePlayersKill()
        {
            var weak = MonsterSheet.Parse(Monsters.Header.Replace("weight\n", "weight,drop_chance\n") + "weak,약골,1,30,0,0,1,0.4,0,0.5,0.5,1,1,100\n");
            var world = Room(monsters: weak);
            var player = Learned(world.AddPlayer("a", Gear.Wearing("mithril_sword"), FireMage));
            var target = world.SpawnEnemy(weak.Monsters[0], player.Position + new Vec2(0, -1));
            world.UseSkill(player.Id, Slot(player, "flame_brand"), Vec2.Zero);
            // The sword's lowest 21, fire mage's 15% more: 24 of 30, and the burn's 30% of 24 finishes it.
            var hit = AttackOnce(world, player);
            Assume.That(target.IsDead, Is.False, "a critical hit killed it at once");
            Assert.AreEqual(24, hit.Single(e => e.Type == SimEventType.Hit).Amount);

            var events = Run(world, World.BurnSeconds + 0.5f);
            Assert.IsTrue(events.Any(e => e.Type == SimEventType.Died && e.Source == target.Id));
            Assert.IsTrue(world.GroundLoot.Any() || player.Inventory.Items.Count > 0, "it dropped what it carried (and the player may have picked it up)");
        }

        [Test]
        public void ColdSlowsAMonsterDown()
        {
            var world = Room(40);
            // Two lanes far apart: in each a player shoots a slime six tiles off once, with cold in one and not the other.
            var frost = Learned(world.AddPlayer("frost", Gear.Wearing("copper_staff"), FrostBrander));
            var plain = Learned(world.AddPlayer("plain", Gear.Wearing("copper_staff")));
            Moves.Walk(world, frost, TileMap.Center(5, 10));
            Moves.Walk(world, plain, TileMap.Center(5, 30));
            world.MovePlayer(frost.Id, frost.Position, new Vec2(1, 0), 1);
            world.MovePlayer(plain.Id, plain.Position, new Vec2(1, 0), 1);
            var chilled = world.SpawnEnemy(Slime, TileMap.Center(11, 10));
            var free = world.SpawnEnemy(Slime, TileMap.Center(11, 30));
            Assert.IsTrue(world.UseSkill(frost.Id, Slot(frost, "test_frost"), Vec2.Zero));
            world.SetAttacking(frost.Id, true);
            world.SetAttacking(plain.Id, true);
            world.Step();
            world.SetAttacking(frost.Id, false);
            world.SetAttacking(plain.Id, false);
            Run(world, 0.7f);
            Assert.IsTrue(chilled.Afflictions.Chilled, "the frost bolt landed");
            Assert.IsFalse(free.Afflictions.Chilled);

            Run(world, 1.2f);
            float behind = Vec2.Distance(chilled.Position, frost.Position) - Vec2.Distance(free.Position, plain.Position);
            Assert.Greater(behind, 0.6f, "the chilled slime lags behind");
            Run(world, World.ChillSeconds);
            Assert.IsFalse(chilled.Afflictions.Chilled, "the chill wears off");
        }

        [Test]
        public void LightningJumpsToTheTwoNearestForHalf()
        {
            var world = Room();
            var player = Learned(world.AddPlayer("a", Gear.Wearing("copper_bow"), StormBrander));
            world.MovePlayer(player.Id, player.Position, new Vec2(1, 0), 1);
            Assert.IsTrue(world.UseSkill(player.Id, Slot(player, "test_storm"), Vec2.Zero));
            var target = world.SpawnEnemy(Dummy, player.Position + new Vec2(4, 0));
            var near = world.SpawnEnemy(Dummy, target.Position + new Vec2(0, 1.5f));
            var nearer = world.SpawnEnemy(Dummy, target.Position + new Vec2(0, -1));
            var third = world.SpawnEnemy(Dummy, target.Position + new Vec2(2.5f, 1.5f));
            var far = world.SpawnEnemy(Dummy, target.Position + new Vec2(0, 6));

            AttackOnce(world, player);
            var events = Run(world, 0.5f);

            int dealt = events.First(e => e.Type == SimEventType.Hit && e.Target == target.Id).Amount;
            var chains = events.Where(e => e.Type == SimEventType.Chained).ToList();
            CollectionAssert.AreEquivalent(new[] { near.Id, nearer.Id }, chains.Select(e => e.Target));
            Assert.IsTrue(chains.All(e => e.Source == target.Id));
            foreach (var jumped in new[] { near, nearer })
            {
                int amount = events.Single(e => e.Type == SimEventType.Hit && e.Target == jumped.Id).Amount;
                Assert.AreEqual(dealt * World.ChainShare, amount, 1);
            }
            Assert.AreEqual(Dummy.Health, third.Health, "only two");
            Assert.AreEqual(Dummy.Health, far.Health);
        }

        [Test]
        public void MonstersResistOrAreWeakToElements()
        {
            Assert.AreEqual(50, IceSlime.Resist(SkillTag.Cold));
            Assert.AreEqual(-25, IceSlime.Resist(SkillTag.Fire));
            Assert.AreEqual(0.5f, World.ElementFactor(IceSlime, SkillTag.Magic | SkillTag.Cold), 0.001f);
            Assert.AreEqual(1.25f, World.ElementFactor(IceSlime, SkillTag.Magic | SkillTag.Fire), 0.001f);
            Assert.AreEqual(1.25f, World.ElementFactor(IceSlime, SkillTag.Cold | SkillTag.Fire), 0.001f, "the weakest resistance counts");
            Assert.AreEqual(1, World.ElementFactor(IceSlime, SkillTag.Melee), 0.001f);

            // No one is immune (Docs/ElementRework.md 3.1): the cold takes hold of an ice slime, for half the damage.
            var world = Room();
            var player = Learned(world.AddPlayer("a", Gear.Wearing("copper_sword"), Cryomancer));
            var slime = world.SpawnEnemy(IceSlime, player.Position + new Vec2(1.5f, 0));
            world.UseSkill(player.Id, Slot(player, "rime_ring"), Vec2.Zero);
            Assert.Less(slime.Health, IceSlime.Health);
            Assert.IsTrue(slime.Afflictions.Chilled, "what an element leaves behind does not ask the resistance");

            var data = MonsterSheet.Parse(Monsters.Header.Replace("weight\n", "weight,resist,element\n") +
                "a,가,1,1,0,0,1,0.3,0,0.5,0.5,1,1,water:10,\n" +
                "b,나,1,1,0,0,1,0.3,0,0.5,0.5,1,1,fire:51,\n" +
                "c,다,1,1,0,0,1,0.3,0,0.5,0.5,1,1,,magic\n");
            Assert.IsTrue(data.Errors.Any(e => e.Contains("2행") && e.Contains("water")), string.Join("\n", data.Errors));
            Assert.IsTrue(data.Errors.Any(e => e.Contains("3행") && e.Contains("50")), string.Join("\n", data.Errors));
            Assert.IsTrue(data.Errors.Any(e => e.Contains("4행") && e.Contains("element")), string.Join("\n", data.Errors));
        }

        // Docs/ElementRework.md 3: every boss has one weakness and one resistance, every monster at most one of each
        // and no more than half off; every element is someone's weakness.
        [Test]
        public void EveryKindsWeaknessesAndResistancesStayInTheirBounds()
        {
            foreach (var boss in Bosses.Shipped.Bosses)
            {
                Assert.AreEqual(1, boss.Resists.Weaknesses.Count(), boss.Id);
                Assert.AreEqual(1, boss.Resists.Resistances.Count(), boss.Id);
                Assert.AreEqual(1.2f, World.ElementFactor(boss, boss.Resists.Weaknesses.Single()), 0.001f, boss.Id);
                Assert.AreEqual(0.75f, World.ElementFactor(boss, boss.Resists.Resistances.Single()), 0.001f, boss.Id);
            }
            foreach (var monster in Monsters.Shipped.Monsters)
            {
                Assert.AreEqual(1, monster.Resists.Weaknesses.Count(), monster.Id);
                Assert.LessOrEqual(monster.Resists.Resistances.Count(), 1, monster.Id);
                Assert.IsTrue(World.ElementOrder.All(e => monster.Resist(e) <= ElementResists.MonsterCap), monster.Id);
            }
            foreach (var element in World.ElementOrder)
            {
                Assert.IsTrue(Bosses.Shipped.Bosses.Any(b => b.Resist(element) < 0), $"a boss weak to {element}");
                Assert.IsTrue(Monsters.Shipped.Monsters.Any(m => m.Resist(element) < 0), $"a monster weak to {element}");
            }
        }

        // A burn stack bites by its lighter's fire damage, so the bearer's resistance cuts it there.
        [Test]
        public void BurnStacksAreCutByFireResistanceAndGrownByItsWeakness()
        {
            var world = Room();
            var magma = world.SpawnEnemy(Monsters.Shipped.Find("magma_slime"), new Vec2(10, 10));
            var spores = world.SpawnEnemy(Monsters.Shipped.Find("spore_shooter"), new Vec2(12, 10));
            foreach (var enemy in new[] { magma, spores }) enemy.Afflictions.Stack(2, 1, 30, 1);
            Assert.AreEqual(1f, magma.Afflictions.BurnPerTick, 0.001f, "two stacks at half");
            Assert.AreEqual(2.5f, spores.Afflictions.BurnPerTick, 0.001f, "two stacks at a quarter more");
        }

        // What a blow shows of a monster is known to everyone in the room, and felling it tells the rest (4.3); an
        // element of no use to know is a discovery too. The save and the wire keep it.
        [Test]
        public void WhatAnElementDoesIsLearnedByStrikingAndFellingAndSharedByTheRoom()
        {
            var world = Room();
            var player = Learned(world.AddPlayer("a", Gear.Wearing("copper_sword"), Cryomancer));
            var friend = world.AddPlayer("b", null);
            var slime = world.SpawnEnemy(IceSlime, player.Position + new Vec2(1.5f, 0));
            Assert.AreEqual(SkillTag.None, Records.ElementsKnown(player.Records, IceSlime));
            world.UseSkill(player.Id, Slot(player, "rime_ring"), Vec2.Zero);
            Assert.AreEqual(SkillTag.Cold, Records.ElementsKnown(player.Records, IceSlime));
            Assert.AreEqual(SkillTag.Cold, Records.ElementsKnown(friend.Records, IceSlime), "the room shares it");

            slime.Health = 0.5f;
            slime.Afflictions.Burn(30, 30, friend.Id);
            Run(world, 1);
            Assume.That(slime.IsDead);
            Assert.AreEqual(World.ElementTags, Records.ElementsKnown(player.Records, IceSlime), "felled: all of it");
            var kept = player.Records.Select(r => (r.Key.Kind.ToString(), r.Key.Id, r.Value)).ToList();
            World.RestoreRecords(friend, kept, null);
            Assert.AreEqual(World.ElementTags, Records.ElementsKnown(friend.Records, IceSlime));

            // One of the gate's pair tells of both.
            var pair = Bosses.Shipped.Bosses.Single(b => b.Id == "gate_twins");
            World.RestoreRecords(friend, new[] { (nameof(RecordKind.Boss), pair.Id, 1) }, null);
            Assert.AreEqual(World.ElementTags, Records.ElementsKnown(friend.Records, pair.Twin));
        }

        [Test]
        public void ColdMonstersChillThePlayersTheyHit()
        {
            var world = Room();
            var player = Learned(world.AddPlayer("a", Gear.Wearing("copper_sword")));
            world.SpawnEnemy(IceSlime, player.Position + new Vec2(0.9f, 0));
            float speed = player.MoveSpeed;

            var events = Run(world, 1.5f);
            Assume.That(events.Any(e => e.Type == SimEventType.Hit && e.Target == player.Id), "the slime struck");
            Assert.IsTrue(player.Afflictions.Chilled);
            Assert.AreEqual(speed * World.PlayerChillSpeed, player.MoveSpeed, 0.001f);
        }

        [Test]
        public void AddedFireIsAHitOfItsOwnThatBurnsAndThatFireResistanceCuts()
        {
            var world = Room();
            var worn = new Equipment();
            worn.Equip(Gear.Plain("iron_sword", 0, Rarity.Uncommon, Gear.Affix("embered", 6)));
            var player = world.AddPlayer("a", worn);
            Assert.AreEqual(6, player.Stats.FireAdded, 0.001f, "what the affix adds");
            Assert.AreEqual(0, player.Stats.ColdAdded);
            var dummy = world.SpawnEnemy(Dummy, player.Position + new Vec2(0, -1));

            var events = AttackOnce(world, player);
            var hits = events.Where(e => e.Type == SimEventType.Hit && e.Target == dummy.Id).ToList();
            Assert.AreEqual(2, hits.Count, "the blow, then the fire");
            Assert.AreEqual(0, hits[0].Cause);
            Assert.AreEqual(SkillTag.Fire, World.ElementOfCause(hits[1].Cause));
            Assert.IsTrue(dummy.Afflictions.Burning, "the fire burns though the sword itself is not fire");
            Assert.AreEqual(hits[1].Amount * World.BurnShare, dummy.Afflictions.BurnPerTick * dummy.Afflictions.BurnTicks, 1, "burning from the fire's share only");

            // The element goes over the wire in the crit byte.
            var sent = SnapshotMessage.Decode(new SnapshotMessage(1, new SelfState(0, new Vec2(1, 1), 50, 100, 5), new EntityState[0], new ProjectileState[0],
                new HazardState[0], hits).Encode());
            Assert.AreEqual(hits[1].Cause, sent.Events[1].Cause);
            Assert.AreEqual(0, sent.Events[0].Cause);
            Assert.AreEqual(hits[1].Critical, sent.Events[1].Critical);
        }

        [Test]
        public void AffixesAddEveryElementToWeaponsAndTheTreeGrowsIt()
        {
            foreach (var element in World.ElementOrder)
                Assert.IsTrue(Gear.Data.Affixes.Any(a => a.Tiers.Count > 0 && a.Tiers.All(t => World.ElementOfAdded(t.Modifier.Stat) == element)), $"an affix adds {element}");
            // The tree's weapon-fire points add to it, and "Fire:Damage" grows it.
            var sheet = new StatSheet();
            sheet.Add(new Modifier(StatType.FireDamage, ModifierKind.Flat, 10));
            sheet.Add(new Modifier(StatType.Damage, ModifierKind.Increased, 20, SkillTag.Fire));
            sheet.Add(new Modifier(StatType.Damage, ModifierKind.Increased, 30, SkillTag.Cold));
            Assert.AreEqual(1.2, sheet.Scale(StatType.Damage, SkillTag.Melee | SkillTag.Fire), 1e-6, "cold's increase is not fire's");
            Assert.That(Classes.Shipped.Passives.Count(n => !n.IsStart), Is.GreaterThanOrEqualTo(Leveling.MaxLevel - 1), "a point for every level has somewhere to go");
        }

        [Test]
        public void TheElectromancerBringsLightning()
        {
            // 전격술사 (Docs/ClassW1/electromancer.md): eleven skills and two ultimates, all lightning.
            CollectionAssert.AreEqual(new[] { "chain_lightning", "static_charge", "lightning_leap", "thunderclap", "overload", "ball_lightning", "storm_mantle",
                "current_chain", "lightning_rod", "static_field", "thunderfall", "thunder_god", "thunder_storm" }, StormCaller.Skills.Select(s => s.Id));
            Assert.IsTrue(StormCaller.Skills.All(s => (s.Tags & SkillTag.Lightning) != 0));
        }
    }
}
