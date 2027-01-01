using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // The codex (도감) reads the sheets: every page opens, every link leads somewhere, and what it says drops is what drops.
    public class CodexTests
    {
        static Codex _codex;
        static Codex Shipped => _codex ??= new Codex(Monsters.Shipped, Bosses.Shipped.Bosses, Gear.Data, Tiles.Shipped, People.Shipped, Tales.Shipped, Guide.Shipped);

        static IEnumerable<CodexRef> Foes => Shipped.Monsters.Select(m => CodexRef.Of(m)).Concat(Shipped.Bosses.Select(b => CodexRef.Of(b)));

        static IEnumerable<CodexLine> Links(CodexRef page) => page.IsItem
            ? Shipped.Sources(page).Concat(Shipped.Uses(page)).SelectMany(s => s.Lines)
            : Shipped.Drops(page).SelectMany(s => s.Lines).Concat(Shipped.Where(page)).Concat(Shipped.Tactics(page));

        [Test]
        public void EveryLinkLeadsToAPage()
        {
            foreach (var page in Foes.Concat(Shipped.Items.Select(i => i.Page)))
                foreach (var line in Links(page))
                {
                    Assert.That(line.Text, Is.Not.Empty, page.Id);
                    if (!line.Page.IsNone) Assert.That(Shipped.Has(line.Page), $"{page.Id} → {line.Page.Kind} {line.Page.Id}");
                    if (line.Filter is CodexFilter filter) Assert.That(Shipped.Find(filter), Is.Not.Empty, $"{page.Id}: {line.Text}");
                    Assert.That(line.Percent, Is.InRange(0, 100), $"{page.Id}: {line.Text}");
                }
        }

        [Test]
        public void EveryFoeSaysWhereItIsWhatItLeavesAndHowToFightIt()
        {
            var nowhere = Foes.Where(p => Shipped.Where(p).Count == 0).Select(p => p.Id).ToList();
            var nothing = Foes.Where(p => Shipped.Drops(p).Count == 0).Select(p => p.Id).ToList();
            var silent = Foes.Where(p => Shipped.Tactics(p).Count == 0).Select(p => p.Id).ToList();
            Assert.That(string.Join(", ", nowhere), Is.Empty, "곳");
            Assert.That(string.Join(", ", nothing), Is.Empty, "드랍");
            Assert.That(string.Join(", ", silent), Is.Empty, "공략");
        }

        [Test]
        public void AFoeOfAnElementNamesTheTonicAgainstIt()
        {
            foreach (var page in Foes)
            {
                var tonics = Shipped.Tactics(page).Where(l => Shipped.Item(l.Page)?.Consumable?.IsTonic == true).ToList();
                var element = Shipped.ElementOf(page);
                Assert.That(tonics.Count, element == SkillTag.None ? Is.Zero : Is.GreaterThan(0), page.Id);
                Assert.That(tonics.All(l => Shipped.Item(l.Page).Consumable.Buff.Any(m => (m.Tags & element) != 0)), page.Id);
            }
        }

        [Test]
        public void WhatAnEnchantAsksForSaysSo()
        {
            foreach (var weapon in Gear.Data.Bases.Where(b => b.Slot == ItemSlot.Weapon && !b.IsPickaxe && !b.IsHidden))
                foreach (var element in World.ElementOrder)
                {
                    var (_, material, _) = World.EnchantCost(new Item(weapon, weapon.Level, Rarity.Common, Array.Empty<Modifier>(), Array.Empty<ItemAffix>(), 0), element, Gear.Data).Value;
                    var said = World.EnchantsWith(material.Id).Where(e => e.Element == element && e.From <= Math.Max(1, weapon.Level) && (e.To == 0 || weapon.Level <= e.To));
                    Assert.That(said.Count(), Is.EqualTo(1), $"{weapon.Id} {element}");
                    Assert.That(Shipped.Uses(CodexRef.Of(material)).SelectMany(s => s.Lines).Any(l => l.Text == $"무기에 {StatText.TagNames(element)} 인첸트"), $"{material.Id} {element}");
                }
        }

        [Test]
        public void EveryItemSaysWhereItComesFrom()
        {
            // What the sheets give nowhere, as their pages say: the uniques of the void band's elites (no monster that leads
            // one is of that band) and the old rift key.
            static bool Gone(CodexItem i) => i.Gear?.IsEliteUnique == true && i.Band == DamageBands.RiftBand || i.Material?.Id == World.RiftKey;
            Assert.That(Shipped.Items.Where(Gone).All(i => Shipped.Sources(i.Page).Count == 0), "이제 나오는 곳이 있으면 위의 예외를 지운다");
            var lost = Shipped.Items.Where(i => !Gone(i) && Shipped.Sources(i.Page).Count == 0).Select(i => $"{i.Page.Id}({i.Name})").ToList();
            Assert.That(string.Join(", ", lost), Is.Empty);
        }

        [Test]
        public void ADropIsOnBothPages()
        {
            foreach (var foe in Foes)
                foreach (var line in Shipped.Drops(foe).SelectMany(s => s.Lines).Where(l => !l.Page.IsNone))
                    Assert.That(Shipped.Sources(line.Page).SelectMany(s => s.Lines).Any(l => l.Page == foe), $"{line.Page.Id} ← {foe.Id}");
        }

        [Test]
        public void EveryLegendaryOfABossIsOnItsPage()
        {
            foreach (var boss in Shipped.Bosses)
            {
                var said = Shipped.Drops(CodexRef.Of(boss)).SelectMany(s => s.Lines).Select(l => l.Page).ToList();
                foreach (var gear in Gear.Data.Bases.Where(b => b.Legendary == boss.Id && !b.IsHidden)) Assert.That(said, Does.Contain(CodexRef.Of(gear)), $"{boss.Id}: {gear.Id}");
            }
        }

        [Test]
        public void ElementsAreThoseTheGameHas()
        {
            foreach (var monster in Shipped.Monsters)
            {
                var said = Shipped.Elements(CodexRef.Of(monster));
                Assert.That(said.Select(e => e.Element), Is.EqualTo(World.ElementOrder));
                foreach (var (element, resist) in said) Assert.That(resist, Is.EqualTo(monster.Resist(element)));
            }
            foreach (var boss in Shipped.Bosses)
            {
                var said = Shipped.Elements(CodexRef.Of(boss));
                Assert.That(said.Select(e => e.Element), Is.EqualTo(World.ElementOrder));
                foreach (var (element, resist) in said) Assert.That(resist, Is.EqualTo(boss.Resist(element)));
            }
        }

        [Test]
        public void WhatAnElementDoesIsToldOnceItIsFoundOut()
        {
            var records = new Dictionary<(RecordKind Kind, string Id), int>();
            var monster = CodexRef.Of(Shipped.Monsters[0]);
            var boss = CodexRef.Of(Shipped.Bosses[0]);
            Assert.That(Shipped.ElementsKnown(monster, records), Is.EqualTo(SkillTag.None));
            Assert.That(Shipped.ElementsKnown(boss, records), Is.EqualTo(SkillTag.None));
            records[(RecordKind.Kill, monster.Id)] = 1;
            records[(RecordKind.Boss, boss.Id)] = 1;
            Assert.That(Shipped.ElementsKnown(monster, records), Is.EqualTo(World.ElementTags));
            Assert.That(Shipped.ElementsKnown(boss, records), Is.EqualTo(World.ElementTags));
        }

        [Test]
        public void EveryMonsterStandsUnderAHeading()
        {
            foreach (var monster in Shipped.Monsters) Assert.That(Shipped.HomeOf(monster), Is.Not.Null.And.Not.Empty, monster.Id);
        }

        [TestCase("거미", "거미", 0)]
        [TestCase("동굴 거미", "거미", 1)]
        [TestCase("거미", "검", 2)]
        [TestCase("거미", "거ㅁ", 2)]
        [TestCase("거미", "ㄱㅁ", 2)]
        [TestCase("동굴 거미", "ㄱㅁ", 3)]
        [TestCase("동굴 거미", "ㄴㅁ", -1)]
        [TestCase("동굴 거미", "굴거", 1)]
        [TestCase("거미", "나비", -1)]
        public void NamesAreFoundAsTheyAreTyped(string name, string words, int rank) => Assert.That(CodexSearch.Rank(name, words), Is.EqualTo(rank));

        [Test]
        public void FiltersNarrowAndSearchFinds()
        {
            Assert.That(Shipped.Find(default).Count, Is.EqualTo(Shipped.Items.Count));
            foreach (var item in Shipped.Items) Assert.That(Shipped.Find(new CodexFilter { Search = item.Name }).Select(i => i.Name), Does.Contain(item.Name));
            foreach (CodexCategory category in Enum.GetValues(typeof(CodexCategory)))
            {
                var found = Shipped.Find(new CodexFilter { Category = category });
                Assert.That(found, Is.Not.Empty, category.ToString());
                foreach (string group in Shipped.Groups(category)) Assert.That(Shipped.Find(new CodexFilter { Category = category, Group = group }), Is.Not.Empty, group);
            }
        }
    }
}
