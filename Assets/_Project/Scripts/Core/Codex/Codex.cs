using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // What a page of the codex is about.
    public enum CodexKind : byte
    {
        None,
        Monster,
        Boss,
        Gear,
        Material,
        Consumable,
        Rune,
    }

    // One page: what it is about and its id in its sheet.
    public readonly struct CodexRef : IEquatable<CodexRef>
    {
        public CodexRef(CodexKind kind, string id)
        {
            Kind = kind;
            Id = id;
        }

        public CodexKind Kind { get; }
        public string Id { get; }
        public bool IsNone => Kind == CodexKind.None;
        public bool IsItem => Kind >= CodexKind.Gear;
        public bool Equals(CodexRef other) => Kind == other.Kind && Id == other.Id;
        public override bool Equals(object other) => other is CodexRef page && Equals(page);
        public override int GetHashCode() => ((int)Kind * 397) ^ (Id?.GetHashCode() ?? 0);
        public override string ToString() => $"{Kind}:{Id}";
        public static bool operator ==(CodexRef a, CodexRef b) => a.Equals(b);
        public static bool operator !=(CodexRef a, CodexRef b) => !a.Equals(b);

        public static CodexRef Of(object thing) => thing switch
        {
            MonsterDefinition m => new CodexRef(CodexKind.Monster, m.Id),
            BossDefinition b => new CodexRef(CodexKind.Boss, b.Id),
            ItemBase i => new CodexRef(CodexKind.Gear, i.Id),
            MaterialDefinition m => new CodexRef(CodexKind.Material, m.Kind.Id),
            ConsumableDefinition c => new CodexRef(CodexKind.Consumable, c.Id),
            RuneDefinition r => new CodexRef(CodexKind.Rune, r.Id),
            _ => default,
        };
    }

    // The first thing the item list is narrowed by.
    public enum CodexCategory : byte
    {
        All,
        Weapon,
        Armor,
        Jewelry,
        Tool,
        Consumable,
        Rune,
        Crop,
        Fish,
        Build,
        Material,
    }

    public enum CodexGrade : byte
    {
        Any,
        Ordinary,
        Set,
        // Uniques of the elites' (item_bases.csv legendary "elite").
        Unique,
        Legendary,
    }

    // One thing a player can hold, as the item list shows it.
    public sealed class CodexItem
    {
        internal CodexItem(CodexRef page, object thing, string name, CodexCategory category, string group, int level, CodexGrade grade, string words)
        {
            Page = page;
            Thing = thing;
            Name = name;
            Category = category;
            Group = group;
            Level = level;
            Grade = grade;
            Words = CodexSearch.Normal(words);
            Jamo = CodexSearch.Jamo(Words);
            Initials = CodexSearch.Initials(CodexSearch.Normal(name));
        }

        public CodexRef Page { get; }
        // Its ItemBase, MaterialDefinition, ConsumableDefinition or RuneDefinition.
        public object Thing { get; }
        public ItemBase Gear => Thing as ItemBase;
        public MaterialDefinition Material => Thing as MaterialDefinition;
        public ConsumableDefinition Consumable => Thing as ConsumableDefinition;
        public RuneDefinition Rune => Thing as RuneDefinition;
        // Comes by chance out of a level's gear, runes or potions, rather than by its own name.
        public bool IsPooled => Material == null;
        public string Name { get; }
        public CodexCategory Category { get; }
        // Within its category: a weapon's kind, an armour's slot; "" where the category has no groups.
        public string Group { get; }
        // 0 for what has none (materials).
        public int Level { get; }
        // The damage band of its level (DamageBands), 0 without a level.
        public int Band => Level <= 0 ? 0 : DamageBands.BandOfLevel(Level);
        public CodexGrade Grade { get; }
        internal string Words { get; }
        internal string Jamo { get; }
        internal string Initials { get; }
    }

    // How the item list is narrowed: every part that is not its default must hold.
    public struct CodexFilter
    {
        public CodexCategory Category;
        // A CodexItem.Group, or null for all.
        public string Group;
        // A damage band (1..DamageBands.Bands), or 0 for all.
        public int Band;
        public CodexGrade Grade;
        public string Search;

        public bool IsOpen => Category == CodexCategory.All && Group == null && Band == 0 && Grade == CodexGrade.Any && string.IsNullOrWhiteSpace(Search);
    }

    // One line of what a monster leaves or of where a thing comes from or goes: words, perhaps with a page to turn to
    // (or a narrowed item list), and a chance.
    public sealed class CodexLine
    {
        internal CodexLine(string text, CodexRef page = default, float percent = 0, int min = 1, int max = 1, string note = "", CodexFilter? filter = null, Rarity? grade = null)
        {
            Text = text;
            Page = page;
            Percent = percent;
            Min = min;
            Max = Math.Max(min, max);
            Note = note;
            Filter = filter;
            Grade = grade;
        }

        public string Text { get; }
        public CodexRef Page { get; }
        // The item list this line stands for ("gear of this level"), when it is not one thing.
        public CodexFilter? Filter { get; }
        // In a hundred; 100 always, 0 where no chance is meant.
        public float Percent { get; }
        public int Min { get; }
        public int Max { get; }
        public string Note { get; }
        public Rarity? Grade { get; }
        public bool Turns => !Page.IsNone || Filter != null;
        public string CountText => Max <= 1 ? "" : Min == Max ? $"{Min}개" : $"{Min}~{Max}개";
        public string PercentText => Percent <= 0 ? "" : Percent >= 100 ? "항상" : Percent >= 10 ? $"{Percent:0}%" : Percent >= 1 ? $"{Percent:0.#}%" : $"{Percent:0.##}%";
    }

    public sealed class CodexSection
    {
        internal CodexSection(string title, IReadOnlyList<CodexLine> lines, string note = "")
        {
            Title = title;
            Lines = lines;
            Note = note;
        }

        public string Title { get; }
        public IReadOnlyList<CodexLine> Lines { get; }
        public string Note { get; }
    }

    // The pages of the codex (사용자 요청, 2027-01-02): every monster and boss with what hurts it, where it is and what it
    // leaves, and every item with where it comes from and what it is for. All of it is worked out from the sheets and the
    // rules the host rolls by, never listed by hand, so what the sheets gain the codex gains. Only reads; the host's world
    // knows nothing of it.
    public sealed partial class Codex
    {
        readonly MonsterData _monsters;
        readonly IReadOnlyList<BossDefinition> _bosses;
        // As the sheet lists them, which is how the host places them.
        readonly IReadOnlyList<BossDefinition> _order;
        readonly LootData _loot;
        readonly TileData _tiles;
        readonly NpcData _npcs;
        readonly StoryData _story;
        readonly GuideData _guide;
        readonly LootGenerator _generator;
        readonly BossForge _forge;
        readonly LootConfig _config = new LootConfig();
        readonly Dictionary<CodexRef, CodexItem> _items = new Dictionary<CodexRef, CodexItem>();

        public Codex(MonsterData monsters, IEnumerable<BossDefinition> bosses, LootData loot, TileData tiles, NpcData npcs = null, StoryData story = null, GuideData guide = null)
        {
            _monsters = monsters;
            _order = (bosses ?? Enumerable.Empty<BossDefinition>()).Where(b => !b.IsSecond).Distinct().ToList();
            _bosses = _order.OrderBy(b => b.Level).ToList();
            _loot = loot;
            _forge = new BossForge(loot, bosses);
            _tiles = tiles;
            _npcs = npcs;
            _story = story;
            _guide = guide;
            _generator = loot != null && loot.Success && loot.Bases.Count > 0 ? new LootGenerator(loot, _config) : null;
            Monsters = (_monsters?.Monsters ?? Array.Empty<MonsterDefinition>()).OrderBy(m => m.Band).ThenBy(m => m.Level).ToList();
            // One that is met nowhere (a body kept for tests, slime_king) has no page.
            Monsters = Monsters.Where(m => Where(CodexRef.Of(m)).Count > 0).ToList();
            Items = ListItems();
            foreach (var item in Items) _items[item.Page] = item;
        }

        public IReadOnlyList<MonsterDefinition> Monsters { get; }
        public IReadOnlyList<BossDefinition> Bosses => _bosses;
        // Everything a player can come to hold, by category, then level and sheet order. Weapon kinds no class uses are left
        // out (ItemBase.IsHidden): they do not drop and are not made.
        public IReadOnlyList<CodexItem> Items { get; }

        public MonsterDefinition Monster(string id) => Monsters.FirstOrDefault(m => m.Id == id);
        public BossDefinition Boss(string id) => _bosses.FirstOrDefault(b => b.Id == id);
        public CodexItem Item(CodexRef page) => _items.TryGetValue(page, out var item) ? item : null;
        public bool Has(CodexRef page) => page.Kind == CodexKind.Monster ? Monster(page.Id) != null : page.Kind == CodexKind.Boss ? Boss(page.Id) != null : Item(page) != null;

        // ---- The item list ----

        public static string CategoryName(CodexCategory category) => category switch
        {
            CodexCategory.All => "전체",
            CodexCategory.Weapon => "무기",
            CodexCategory.Armor => "방어구",
            CodexCategory.Jewelry => "장신구",
            CodexCategory.Tool => "도구",
            CodexCategory.Consumable => "물약·음식",
            CodexCategory.Rune => "룬",
            CodexCategory.Crop => "농사",
            CodexCategory.Fish => "물고기",
            CodexCategory.Build => "설치물",
            _ => "재료",
        };

        public static string GradeName(CodexGrade grade) => grade switch
        {
            CodexGrade.Ordinary => "일반",
            CodexGrade.Set => "세트",
            CodexGrade.Unique => "고유",
            CodexGrade.Legendary => "전설",
            _ => "전체",
        };

        List<CodexItem> ListItems()
        {
            var items = new List<CodexItem>();
            if (_loot == null) return items;
            foreach (var gear in _loot.Bases)
            {
                if (gear.IsHidden) continue;
                string tool = gear.Tool ?? "";
                var category = tool.Length > 0 ? CodexCategory.Tool : gear.Category switch
                {
                    SlotCategory.Weapon => CodexCategory.Weapon,
                    SlotCategory.Jewelry => CodexCategory.Jewelry,
                    _ => CodexCategory.Armor,
                };
                string group = category == CodexCategory.Tool ? "" : category == CodexCategory.Weapon ? gear.Kind?.Name ?? "" : ItemText.SlotName(gear.Slot);
                var grade = gear.IsEliteUnique ? CodexGrade.Unique : gear.IsLegendary ? CodexGrade.Legendary : gear.SetId.Length > 0 ? CodexGrade.Set : CodexGrade.Ordinary;
                items.Add(new CodexItem(CodexRef.Of(gear), gear, gear.Name, category, group, Math.Max(gear.Level, 1), grade, $"{gear.Name} {group} {gear.Set?.Name}"));
            }
            foreach (var consumable in _loot.Consumables)
                items.Add(new CodexItem(CodexRef.Of(consumable), consumable, consumable.Name, CodexCategory.Consumable, consumable.IsFood ? "음식" : "물약", Math.Max(consumable.Level, 1), CodexGrade.Ordinary,
                    consumable.Name));
            foreach (var rune in _loot.Runes)
                items.Add(new CodexItem(CodexRef.Of(rune), rune, rune.Name, CodexCategory.Rune, "", Math.Max(rune.Level, 1), CodexGrade.Ordinary, rune.Name));
            var grown = new HashSet<MaterialDefinition>((_tiles?.Crops ?? Array.Empty<CropDefinition>()).SelectMany(c => new[] { c.Seed, c.HarvestMaterial }).Where(m => m != null).Select(m => m.Kind));
            foreach (var material in _loot.Materials)
            {
                // A silver or golden one is the same thing (MaterialDefinition.Kind).
                if (material.Base != null) continue;
                var category = material.Fish != null || material.PotCatch ? CodexCategory.Fish : grown.Contains(material) ? CodexCategory.Crop
                    : material.Places != null ? CodexCategory.Build : CodexCategory.Material;
                items.Add(new CodexItem(CodexRef.Of(material), material, material.Name, category, "", 0, CodexGrade.Ordinary, material.Name));
            }
            return items.OrderBy(i => i.Category).ThenBy(i => i.Level).ToList();
        }

        // The groups a category is narrowed by, in the order the items come.
        public IReadOnlyList<string> Groups(CodexCategory category) =>
            category == CodexCategory.All ? Array.Empty<string>() : Items.Where(i => i.Category == category && i.Group.Length > 0).Select(i => i.Group).Distinct().ToList();

        // The items the filter leaves. With words to look for, names that begin with them come first, then names that hold them.
        public List<CodexItem> Find(CodexFilter filter)
        {
            var found = Items.Where(i => (filter.Category == CodexCategory.All || i.Category == filter.Category) && (filter.Group == null || i.Group == filter.Group)
                && (filter.Band == 0 || i.Band == filter.Band) && (filter.Grade == CodexGrade.Any || i.Grade == filter.Grade && i.Level > 0));
            string words = CodexSearch.Normal(filter.Search);
            if (words.Length == 0) return found.ToList();
            return found.Select(i => (Item: i, Rank: CodexSearch.Rank(i, words))).Where(f => f.Rank >= 0).OrderBy(f => f.Rank).Select(f => f.Item).ToList();
        }
    }

    // Looking a name up in Korean as it is typed: a syllable half typed ("거ㅁ", "검" on the way to "거미") finds what it may
    // become, and consonants alone ("ㄱㅁ") find the names that begin their syllables with them. Spaces and case do not count.
    public static class CodexSearch
    {
        const string Leads = "ㄱㄲㄴㄷㄸㄹㅁㅂㅃㅅㅆㅇㅈㅉㅊㅋㅌㅍㅎ";
        static readonly string[] Vowels = { "ㅏ", "ㅐ", "ㅑ", "ㅒ", "ㅓ", "ㅔ", "ㅕ", "ㅖ", "ㅗ", "ㅗㅏ", "ㅗㅐ", "ㅗㅣ", "ㅛ", "ㅜ", "ㅜㅓ", "ㅜㅔ", "ㅜㅣ", "ㅠ", "ㅡ", "ㅡㅣ", "ㅣ" };
        static readonly string[] Tails =
        {
            "", "ㄱ", "ㄲ", "ㄱㅅ", "ㄴ", "ㄴㅈ", "ㄴㅎ", "ㄷ", "ㄹ", "ㄹㄱ", "ㄹㅁ", "ㄹㅂ", "ㄹㅅ", "ㄹㅌ", "ㄹㅍ", "ㄹㅎ", "ㅁ", "ㅂ", "ㅂㅅ", "ㅅ", "ㅆ", "ㅇ", "ㅈ", "ㅊ", "ㅋ", "ㅌ", "ㅍ", "ㅎ",
        };

        public static string Normal(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            // A browser on a Mac may hand over syllables in pieces.
            var kept = text.Normalize(System.Text.NormalizationForm.FormC).Where(c => !char.IsWhiteSpace(c) && c != '·' && c != '\'').Select(char.ToLowerInvariant);
            return new string(kept.ToArray());
        }

        static bool IsSyllable(char c) => c >= '가' && c <= '힣';

        // The letters in the order they are typed.
        public static string Jamo(string text)
        {
            var typed = new System.Text.StringBuilder();
            foreach (char c in text)
            {
                if (IsSyllable(c))
                {
                    int n = c - '가';
                    typed.Append(Leads[n / 588]).Append(Vowels[n % 588 / 28]).Append(Tails[n % 28]);
                    continue;
                }
                // A vowel or a pair of consonants standing alone, half way to a syllable.
                int vowel = c - 'ㅏ';
                int tail = Array.FindIndex(Pairs, p => p.Pair == c);
                if (vowel >= 0 && vowel < Vowels.Length) typed.Append(Vowels[vowel]);
                else if (tail >= 0) typed.Append(Pairs[tail].Letters);
                else typed.Append(c);
            }
            return typed.ToString();
        }

        static readonly (char Pair, string Letters)[] Pairs =
        {
            ('ㄳ', "ㄱㅅ"), ('ㄵ', "ㄴㅈ"), ('ㄶ', "ㄴㅎ"), ('ㄺ', "ㄹㄱ"), ('ㄻ', "ㄹㅁ"), ('ㄼ', "ㄹㅂ"), ('ㄽ', "ㄹㅅ"), ('ㄾ', "ㄹㅌ"), ('ㄿ', "ㄹㅍ"), ('ㅀ', "ㄹㅎ"), ('ㅄ', "ㅂㅅ"),
        };

        public static string Initials(string text) => new string(text.Select(c => IsSyllable(c) ? Leads[(c - '가') / 588] : c).ToArray());

        // Lower is nearer; -1 is not at all.
        internal static int Rank(CodexItem item, string words) => Rank(item.Words, item.Jamo, item.Initials, words);

        public static int Rank(string name, string words)
        {
            string normal = Normal(name);
            return Rank(normal, Jamo(normal), Initials(normal), Normal(words));
        }

        static int Rank(string name, string jamo, string initials, string words)
        {
            if (name.StartsWith(words, StringComparison.Ordinal)) return 0;
            if (name.Contains(words)) return 1;
            string letters = Jamo(words);
            if (letters.All(c => Leads.IndexOf(c) >= 0)) return initials.StartsWith(letters, StringComparison.Ordinal) ? 2 : initials.Contains(letters) ? 3 : -1;
            return jamo.StartsWith(letters, StringComparison.Ordinal) ? 2 : jamo.Contains(letters) ? 4 : -1;
        }
    }
}
