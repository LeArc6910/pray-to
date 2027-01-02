using System;
using System.IO;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // The stepped growth curve (Docs/Bosses.md, 계단식 성장): each tier of gear and each tenth level is a clear jump,
    // and a boss tuned for one tier is a wall for the tier below. These read the shipped sheets, so a number that
    // flattens the stairs fails here.
    public class GrowthCurveTests
    {
        static readonly string[] Tiers = { "copper", "iron", "mithril", "obsidian", "void", "stardust", "orichalcum" };
        static readonly string[] Slots = { "sword", "armor", "helmet", "boots", "ring", "amulet" };

        // The tier of gear a boss is met in: its level's tens (a level 23 boss is a mithril boss), copper below 10.
        static int TierOf(BossDefinition boss) => Math.Min(Tiers.Length, DamageBands.BandOfLevel(boss.Level)) - 1;

        static PlayerStats Wearing(int tier, int level) =>
            PlayerStats.From(Gear.Wearing(Slots.Select(s => $"{Tiers[tier]}_{s}").ToArray()), level: level);

        // Orichalcum splits what was stardust's last stretch in two (levels 45~54 and 55~60, Docs/LevelCap60.md LC7), so its
        // step is about half as much again, not twice.
        static bool HalfStep(int tier) => Tiers[tier] == "orichalcum";

        // Sword hits to bring the boss down, through its armour.
        static float HitsToKill(BossDefinition boss, PlayerStats stats) => boss.Health * (100 + boss.Armor) / 100f / stats.Damage;

        // The share of the character's health the boss's hardest blow takes, through their armour weighed against the
        // boss's band (DamageBands).
        // Past the judgement (warn doom, finisher review B), which is made to kill a full bar.
        static float WorstHit(BossDefinition boss, PlayerStats stats) =>
            boss.Attacks.Where(a => DamageBands.KindOf(a) != HitKind.Doom).Max(a => DamageBands.Taken(a.Damage, stats.Armor, DamageBands.BandOfLevel(boss.Level), DamageBands.KindOf(a))) / stats.MaxHealth;

        static ClassData ClassOf(string stages) =>
            ClassSheet.Parse("id,name,description,passive,level_damage\nown,제 성장,,," + stages + "\ncommon,같은 성장,,,\n",
                "id,name,class,kind,tags,damage,cooldown,radius,speed,range,duration,modifiers,grants,description\na,가,own,nova,fire,50,2,1,,,,,,\nb,나,common,nova,fire,50,2,1,,,,,,\n");

        [Test]
        public void AClassGrowsByItsOwnShareOfTheCommonGrowth()
        {
            var data = ClassOf("90/100/110/95");
            Assert.IsTrue(data.Success, string.Join("\n", data.Errors));
            ClassDefinition[] own = { data.Find("own") }, common = { data.Find("common") };
            foreach (var (level, share) in new[] { (10, 90), (25, 100), (45, 110), (60, 95) })
                Assert.AreEqual((100 + Leveling.DamageAt(level)) * share / 100f - 100, Leveling.DamageAt(level, own), 0.51f, $"level {level}");
            Assert.AreEqual(0, Leveling.DamageAt(1, own), "everyone starts alike");
            Assert.AreEqual(Leveling.DamageAt(30), Leveling.DamageAt(30, common), "a class with none of its own takes the common growth");
            Assert.AreEqual(Leveling.DamageAt(30), Leveling.DamageAt(30, Array.Empty<ClassDefinition>()));
            Assert.AreEqual((Leveling.DamageAt(45, own) + Leveling.DamageAt(45)) / 2f, Leveling.DamageAt(45, own.Concat(common).ToList()), 1f, "two classes take the middle of theirs");
            Assert.Greater(PlayerStats.From(new Equipment(), classes: own, level: 45).Damage, PlayerStats.From(new Equipment(), classes: common, level: 45).Damage);
        }

        [Test]
        public void NoLevelTakesDamageAwayFromAClass()
        {
            foreach (var one in Classes.Shipped.Classes)
                for (int level = 2; level <= Leveling.MaxLevel; level++)
                    Assert.GreaterOrEqual(Leveling.DamageAt(level, new[] { one }), Leveling.DamageAt(level - 1, new[] { one }), $"{one.Name} level {level}");
            foreach (string wrong in new[] { "90/100/130/80", "90/100", "90/100/100/900" })
                Assert.IsTrue(ClassOf(wrong).Errors.Any(e => e.Contains("level_damage")), wrong);
        }

        [Test]
        public void EveryLevelAddsHealthAndDamageAndEveryTenthIsAStep()
        {
            Assert.AreEqual(0, Leveling.HealthAt(1));
            Assert.AreEqual(0, Leveling.DamageAt(1));
            for (int level = 2; level <= Leveling.MaxLevel; level++)
            {
                int health = Leveling.HealthAt(level) - Leveling.HealthAt(level - 1);
                int damage = Leveling.DamageAt(level) - Leveling.DamageAt(level - 1);
                bool step = level % Leveling.StepLevels == 0;
                Assert.AreEqual(Leveling.HealthPerLevel + (step ? Leveling.StepHealth : 0), health, $"health at level {level}");
                Assert.AreEqual(Leveling.DamagePerLevel + (step ? Leveling.StepDamage : 0), damage, $"damage at level {level}");
            }
            // A step is worth several ordinary levels, or it is not felt.
            Assert.GreaterOrEqual(Leveling.StepHealth, 5 * Leveling.HealthPerLevel);
            Assert.GreaterOrEqual(Leveling.StepDamage, 5 * Leveling.DamagePerLevel);
            Assert.AreEqual(10, Leveling.NextStep(1));
            Assert.AreEqual(20, Leveling.NextStep(10));
            Assert.AreEqual(50, Leveling.NextStep(49));
            Assert.AreEqual(60, Leveling.NextStep(50), "the cap is 60 (Docs/LevelCap60.md)");
            Assert.AreEqual(0, Leveling.NextStep(60));
            Assert.AreEqual(60, Leveling.MaxLevel);
            Assert.AreEqual(6, Leveling.StepsAt(60));
            Assert.AreEqual("레벨 성장 생명력 +57 · 피해 +19% · 다음 계단 Lv 20", Leveling.Summary(10));
            Assert.AreEqual("레벨 성장 생명력 +297 · 피해 +99% · 다음 계단 Lv 60", Leveling.Summary(50));
            Assert.AreEqual("레벨 성장 생명력 +357 · 피해 +119%", Leveling.Summary(60));
        }

        [Test]
        public void TheLevelShowsInTheCharactersNumbers()
        {
            var sword = Gear.Wearing("copper_sword");
            var first = PlayerStats.From(sword, level: 1);
            var ninth = PlayerStats.From(sword, level: 9);
            var tenth = PlayerStats.From(sword, level: 10);
            Assert.AreEqual(PlayerStats.BaseHealth, first.MaxHealth, 0.01f);
            Assert.AreEqual(PlayerStats.BaseHealth + 8 * Leveling.HealthPerLevel, ninth.MaxHealth, 0.01f);
            Assert.AreEqual(ninth.MaxHealth + Leveling.HealthPerLevel + Leveling.StepHealth, tenth.MaxHealth, 0.01f, "the step at level 10");
            Assert.AreEqual(first.Damage * 1.08f, ninth.Damage, 0.01f);
            Assert.AreEqual(first.Damage * 1.19f, tenth.Damage, 0.01f, "the step at level 10");
            // Skills grow with it too: they are worked out from the same damage.
            Assert.AreEqual(first.DamageFor(SkillTag.Magic | SkillTag.Fire) * 1.19f, tenth.DamageFor(SkillTag.Magic | SkillTag.Fire), 0.01f);
            // A character at the top level (60 since 2026-12-01) hits about 2.2 times as hard and has about four and a half times the health of a new one, before gear.
            var top = PlayerStats.From(sword, level: Leveling.MaxLevel);
            Assert.That(top.Damage / first.Damage, Is.InRange(2.0f, 2.4f));
            Assert.That(top.MaxHealth / first.MaxHealth, Is.InRange(4.0f, 5.0f));
        }

        [Test]
        public void EachTierOfGearIsAboutTwiceTheOneBelow()
        {
            for (int tier = 1; tier < Tiers.Length; tier++)
            {
                var below = Wearing(tier - 1, 1);
                var above = Wearing(tier, 1);
                Assert.That(above.Damage / below.Damage, HalfStep(tier) ? Is.InRange(1.45f, 1.75f) : Is.InRange(1.9f, 2.8f), $"{Tiers[tier]} damage over {Tiers[tier - 1]}");
                Assert.That(above.Armor / below.Armor, HalfStep(tier) ? Is.InRange(1.4f, 1.6f) : Is.InRange(1.7f, 2.3f), $"{Tiers[tier]} armour over {Tiers[tier - 1]}");
                float gearHealth = above.MaxHealth - PlayerStats.BaseHealth, gearHealthBelow = below.MaxHealth - PlayerStats.BaseHealth;
                Assert.That(gearHealth / gearHealthBelow, HalfStep(tier) ? Is.InRange(1.4f, 1.6f) : Is.InRange(1.7f, 2.4f), $"{Tiers[tier]} health over {Tiers[tier - 1]}");
            }
        }

        [Test]
        public void ALegendaryIsNeverBelowItsTiersOrdinaryGear()
        {
            foreach (var legendary in Gear.Data.Bases.Where(b => b.Legendary.Length > 0 && b.Slot == ItemSlot.Weapon))
            {
                // The ordinary (ore) weapon of the same kind (Docs/Weapons.md) at or below its level.
                var ordinary = Gear.Data.Bases
                    .Where(b => b.Legendary.Length == 0 && b.Weight > 0 && b.Weight < 40 && b.Slot == ItemSlot.Weapon && b.Level <= legendary.Level && b.Kind == legendary.Kind)
                    .OrderByDescending(b => b.Level).First();
                int Damage(ItemBase b) => b.Implicits.First(m => m.Stat == StatType.Damage && m.Kind == ModifierKind.Flat).Min;
                Assert.GreaterOrEqual(Damage(legendary), Damage(ordinary), $"{legendary.Id} against {ordinary.Id}");
            }
        }

        [Test]
        public void BossesGrowWithTheirLevel()
        {
            // A pair is one fight: both of its healths together. All grew half as much again, but those of level 60,
            // long already, only by a quarter, and the old demon king by a tenth, to be no more than they are (a person's
            // choices, 2027-01-01), and three of the last four twice that (2027-01-02): the ladder is that of the healths before.
            static float Whole(BossDefinition boss) => (boss.Health + (boss.Twin?.Health ?? 0))
                / (boss.Id == "old_demon_king" ? World.KingHealthGrown
                    : boss.Level < 60 ? World.HealthGrown : World.LongHealthGrown * (boss.Id == "black_hydra" ? 1 : World.EndHealthGrown));
            Assert.LessOrEqual(Bosses.Shipped.Find("old_demon_king").Health, Bosses.Shipped.Bosses.Where(b => b.Level >= 60).Min(b => b.Health));
            var ladder = Bosses.Shipped.Fights.OrderBy(b => b.Level).ToList();
            for (int i = 1; i < ladder.Count; i++)
            {
                Assert.GreaterOrEqual(Whole(ladder[i]), Whole(ladder[i - 1]) * 0.9f, $"{ladder[i].Id} after {ladder[i - 1].Id}");
            }
            // The first boss of each tier has well over twice the health of the first of the tier below.
            var firsts = ladder.GroupBy(TierOf).OrderBy(g => g.Key).Select(g => g.First()).ToList();
            Assert.AreEqual(Tiers.Length, firsts.Count, "a boss in every tier");
            for (int i = 1; i < firsts.Count; i++)
            {
                Assert.Greater(Whole(firsts[i]), Whole(firsts[i - 1]) * 2f, $"{firsts[i].Id} after {firsts[i - 1].Id}");
            }
        }

        [Test]
        public void ABossIsAWallForTheTierBelow()
        {
            foreach (var boss in Bosses.Shipped.Fights)
            {
                int tier = TierOf(boss);
                if (tier == 0) continue; // The first boss is met in the first gear: there is nothing below it.
                // Dressed for it, a level over the boss; and a tier down, not yet at the tier's first level.
                var ready = Wearing(tier, boss.Level + 1);
                var behind = Wearing(tier - 1, tier * 10 - 1);

                float slower = HitsToKill(boss, behind) / HitsToKill(boss, ready);
                Assert.Greater(slower, HalfStep(tier) ? 1.6f : 2f, $"{boss.Id}: the tier below takes over twice as long (a half step: 1.6 times; {slower:0.00})");
                // Its finishing blow (2026-11-25, Docs/Difficulty.md): dressed for it, nearly all of the health but not quite,
                // so a full health bar lives through one; a tier down, well past all of it.
                // The sets at the middle of their rolls (HitTable.Wearing): the lowest rolls of the tier do not live through it.
                var middle = PlayerStats.From(HitTable.Wearing(Gear.Data, tier + 1), level: boss.Level + 1);
                var middleBehind = PlayerStats.From(HitTable.Wearing(Gear.Data, tier), level: tier * 10 - 1);
                Assert.That(WorstHit(boss, middle), Is.InRange(0.85f, 0.96f), boss.Id);
                // A finishing blow barely heeds armor (Docs/ArmorCurve.md): the lowest rolls take a little more, near all of it.
                Assert.Greater(WorstHit(boss, ready), WorstHit(boss, middle), $"{boss.Id}: the tier's lowest rolls take more");
                Assert.Greater(WorstHit(boss, ready), 0.93f, $"{boss.Id}: the tier's lowest rolls barely live");
                Assert.Greater(WorstHit(boss, middleBehind), 1.1f, $"{boss.Id}: a tier down its finishing blow kills outright");
            }
        }

        [Test]
        public void TheBiggestBossesHealthStillFitsInASnapshot()
        {
            float Sent(float health)
            {
                var data = new MemoryStream();
                using var writer = new BinaryWriter(data);
                writer.WriteHealth(health);
                data.Position = 0;
                using var reader = new BinaryReader(data);
                float read = reader.ReadHealth();
                Assert.AreEqual(data.Length, data.Position, $"{health}: all that was written is read");
                return read;
            }
            // Small numbers go exactly.
            foreach (float health in new[] { 0f, 0.2f, 1, 690, 32767 }) Assert.AreEqual(MathF.Ceiling(health), Sent(health), $"{health}");
            // Up to a million within a step of 64, never less than the truth, never dead while alive.
            foreach (float health in new[] { 32768f, 65535, 82000, 1_000_000, 1_048_512 })
            {
                Assert.That(Sent(health) - health, Is.InRange(0f, Protocol.CoarseHealthStep), $"{health}");
            }
            // Past it exactly: every boss at each awakening, alone and before four, on the hardest.
            float hardest = DifficultySheet.Current.Levels.Max(l => l.Health);
            foreach (var boss in Bosses.Shipped.Bosses)
            {
                for (int stage = 0; stage <= 10; stage++)
                {
                    foreach (float four in new[] { 1, 1 + 3 * boss.HealthPerPlayer / 100f })
                    {
                        float health = boss.Health * four * hardest * boss.AwakenStep(stage).Health;
                        Assert.Less(health, Protocol.MostHealth, $"{boss.Id} {stage}");
                        if (health > 1_048_512) Assert.AreEqual(MathF.Ceiling(health), Sent(health), $"{boss.Id} {stage}");
                    }
                }
            }
        }

        [Test]
        public void ABiomesMonstersGrowWithTheGearThatReachesThem()
        {
            float Health(string id) => Monsters.Shipped.Find(id).Health;
            // Iron's crystal cave, mithril's lava, obsidian's abyss: each step stands longer.
            Assert.Greater(Health("magma_slime"), Health("crystal_bat") * 1.5f);
            Assert.Greater(Health("abyss_stalker"), Health("magma_slime") * 1.8f);
            // And hits harder: the usual hit of the ordinary (XS~M) monsters of each band, on average, well over the band
            // below's (they are made against the band's health, DamageBands).
            float Usual(int band) => Monsters.Shipped.Monsters.Where(m => m.Band == band && !m.Big)
                .Average(m => m.Damage * DamageBands.UsualPercent(m) / 100f);
            for (int band = 2; band <= 4; band++)
                Assert.Greater(Usual(band), Usual(band - 1) * 1.3f, $"band {band}");
        }
    }
}
