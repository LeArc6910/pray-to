using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // What the page of an item says: what it is, where it comes from and what it is for. All of it is read from the sheets, so a
    // new item, recipe or monster is on its page without a word written here.
    public sealed partial class Codex
    {
        Dictionary<CodexRef, List<CodexLine>> _from;
        readonly Dictionary<CodexRef, IReadOnlyList<CodexSection>> _sources = new Dictionary<CodexRef, IReadOnlyList<CodexSection>>();
        readonly Dictionary<CodexRef, IReadOnlyList<CodexSection>> _uses = new Dictionary<CodexRef, IReadOnlyList<CodexSection>>();

        // ---- What it is ----

        // Its numbers as an item lying in the bag says them, rolls left as ranges.
        public IReadOnlyList<string> About(CodexRef page)
        {
            var lines = new List<string>();
            var item = Item(page);
            if (item == null) return lines;
            if (item.Gear is ItemBase gear)
            {
                if (gear.RequiredLevel > 1) lines.Add($"착용 레벨 {gear.RequiredLevel}");
                if (gear.Slot == ItemSlot.Weapon && gear.Kind != null) lines.Add(ItemText.KindLine(gear));
                if (gear.Slot == ItemSlot.Shield) lines.Add(ItemText.ShieldLine);
                lines.AddRange(gear.Implicits.Select(StatText.Describe));
                lines.AddRange(gear.Effects.Select(e => $"◆ {e.Describe()}"));
                if (gear.ClassBonus.Count > 0) lines.Add(ItemText.ClassLine(gear.ClassId, gear.ClassBonus, null));
                if (gear.Set is GearSet set)
                    foreach (var bonus in set.AllBonuses)
                    {
                        var parts = bonus.Modifiers.Select(StatText.Describe).Concat(bonus.Effects.Select(e => e.Describe())).ToList();
                        if (bonus.ClassBonus.Count > 0) parts.Add(ItemText.ClassLine(bonus.ClassId, bonus.ClassBonus, null));
                        lines.Add($"{set.Name} {bonus.Pieces}개: {string.Join(", ", parts)}");
                    }
                if (gear.MaxSockets > 0) lines.Add($"룬 소켓 최대 {gear.MaxSockets}개");
            }
            else if (item.Rune is RuneDefinition rune)
            {
                foreach (var (category, name) in new[] { (SlotCategory.Weapon, "무기"), (SlotCategory.Armor, "방어구"), (SlotCategory.Jewelry, "장신구") })
                {
                    var given = rune.ModifiersFor(category);
                    if (given.Count > 0) lines.Add($"{name}에 박으면 {string.Join(", ", given.Select(StatText.Describe))}");
                }
            }
            else if (item.Consumable is ConsumableDefinition consumable)
            {
                if (consumable.Description.Length > 0) lines.Add(consumable.Description);
                if (consumable.Heal > 0) lines.Add(consumable.Seconds > 0 ? $"{consumable.Seconds:0.#}초에 걸쳐 {(consumable.RestoresMana ? "마나" : "생명력")} {consumable.Heal} 회복" : $"{(consumable.RestoresMana ? "마나" : "생명력")} {consumable.Heal} 회복");
                if (consumable.Buff.Count > 0) lines.Add($"{consumable.BuffSeconds / 60:0.#}분 동안 {string.Join(", ", consumable.Buff.Select(StatText.Describe))}");
            }
            else if (item.Material is MaterialDefinition material)
            {
                if (material.Description.Length > 0) lines.Add(material.Description);
                if (material.HasQuality) lines.Add("은빛과 금빛으로도 나온다. 좋을수록 비싸다");
            }
            return lines;
        }

        // ---- Where it comes from ----

        static string Times(int min, int max = 0) => max > min ? $"{min}~{max}개" : min > 1 ? $"{min}개" : "";

        // The monsters and bosses whose own list names it (everything but the gear, runes and potions of a level), by page.
        Dictionary<CodexRef, List<CodexLine>> From
        {
            get
            {
                if (_from != null) return _from;
                _from = new Dictionary<CodexRef, List<CodexLine>>();
                void Add(CodexRef page, string name)
                {
                    foreach (var line in Drops(page).SelectMany(s => s.Lines))
                    {
                        if (line.Page.IsNone) continue;
                        if (!_from.TryGetValue(line.Page, out var lines)) _from[line.Page] = lines = new List<CodexLine>();
                        // Once a monster: an elite's coins are still that monster's.
                        if (lines.All(l => l.Page != page)) lines.Add(new CodexLine(name, page, line.Percent, line.Min, line.Max));
                    }
                }
                foreach (var boss in _bosses) Add(CodexRef.Of(boss), boss.Name);
                foreach (var monster in Monsters) Add(CodexRef.Of(monster), monster.Name);
                return _from;
            }
        }

        // The step of ordinary gear a level's pool is (LootGenerator.BasesAt).
        float ShareOfPool(ItemBase gear, int level)
        {
            if (_generator == null) return 0;
            var pool = _generator.BasesAt(level);
            return pool.Contains(gear) ? gear.Weight / (float)pool.Sum(b => b.Weight) : 0;
        }

        static float ShareOf<T>(IEnumerable<T> all, T one, Func<T, int> level, Func<T, int> weight, int at)
        {
            if (level(one) > at || weight(one) <= 0) return 0;
            return weight(one) / (float)all.Where(o => level(o) <= at && weight(o) > 0).Sum(weight);
        }

        // From a pool: the chance a monster leaves one, times this thing's share of what may come.
        List<CodexLine> FromPool(Func<MonsterDefinition, float> chance, Func<int, float> share)
        {
            var lines = new List<CodexLine>();
            foreach (var boss in _bosses)
                if (share(boss.DropLevel) is float part && part > 0 && chance(null) >= 0) lines.Add(new CodexLine(boss.Name, CodexRef.Of(boss), part * 100));
            foreach (var monster in Monsters)
                if (chance(monster) * share(Math.Max(1, monster.Level)) is float percent && percent > 0) lines.Add(new CodexLine(monster.Name, CodexRef.Of(monster), percent));
            return lines;
        }

        // Every way to come by it, the nearest to hand first. Empty only for what the game has no way to give (a test counts them).
        public IReadOnlyList<CodexSection> Sources(CodexRef page)
        {
            if (_sources.TryGetValue(page, out var known)) return known;
            var sections = new List<CodexSection>();
            var item = Item(page);
            if (item != null)
            {
                sections.Add(new CodexSection("만들기", Made(item)));
                if (item.Material != null) sections.Add(new CodexSection("캐고 기르기", Gathered(item.Material)));
                sections.Add(new CodexSection("몬스터와 보스", Dropped(item, out string note), note));
                sections.Add(new CodexSection("상점과 사람들", Given(item.Thing)));
                sections.Add(new CodexSection("탐험과 도전", Found(item)));
                sections.Add(new CodexSection("보상", Rewarded(item.Thing)));
            }
            sections.RemoveAll(s => s.Lines.Count == 0);
            return _sources[page] = sections;
        }

        string StationName(TileType? station) => station is TileType tile ? _tiles?.Find(tile)?.Name ?? "" : "";

        static object MadeBy(Recipe recipe) => (object)recipe.Item ?? (object)recipe.Consumable ?? recipe.Material.Kind;

        List<CodexLine> Made(CodexItem item)
        {
            var lines = new List<CodexLine>();
            foreach (var recipe in _loot.Recipes)
            {
                if (recipe.Hidden || !Equals(MadeBy(recipe), item.Thing)) continue;
                string at = StationName(recipe.Station);
                lines.Add(new CodexLine(at.Length > 0 ? $"{at}에서 만들기" : "맨손으로 만들기", default, 100, recipe.Count, recipe.Count));
                foreach (var (material, count) in recipe.Ingredients) lines.Add(Thing(material.Kind, 0, count, count, "재료"));
            }
            // A boss's piece made from what it leaves (BossForge), once it has been beaten.
            foreach (var gear in item.Gear == null ? Array.Empty<BossGear>() : _forge.Of(item.Gear.Legendary))
            {
                if (gear.Item != item.Gear) continue;
                lines.Add(new CodexLine($"{StationName(gear.Recipe.Station)}의 [보스 장비]에서 만들기", CodexRef.Of(gear.Boss), 100, note: $"{gear.Boss.Name}{LevelGates.Object(gear.Boss.Name)} 쓰러뜨린 뒤"));
                foreach (var (material, count) in gear.Recipe.Ingredients) lines.Add(Thing(material.Kind, 0, count, count, "재료"));
            }
            return lines;
        }

        List<CodexLine> Gathered(MaterialDefinition material)
        {
            var lines = new List<CodexLine>();
            void Add(CodexLine line)
            {
                if (lines.All(l => l.Text != line.Text)) lines.Add(line);
            }
            foreach (var tile in _tiles?.Tiles ?? Array.Empty<TileDefinition>())
            {
                // A thing picked up again after it was put down is no source of it.
                if (tile.Material?.Kind == material && material.Places != tile.Tile) Add(new CodexLine(tile.Name, default, 100, tile.Count, tile.Count, tile.Pickaxe > 0 ? $"곡괭이 단계 {tile.Pickaxe} 이상" : ""));
                if (tile.Extra?.Kind == material) Add(new CodexLine(tile.Name, default, tile.ExtraChance, note: "가끔 함께 나온다"));
            }
            foreach (var pair in World.ForageOf)
                if (pair.Value == material.Id) Add(new CodexLine($"{BiomeMap.Name(pair.Key)}에서 줍기"));
            foreach (var crop in _tiles?.Crops ?? Array.Empty<CropDefinition>())
            {
                if (crop.HarvestMaterial?.Kind == material) Add(new CodexLine($"{crop.Name} 거두기", CodexRef.Of(crop.Seed), 100, crop.Count, crop.Count, $"{crop.Seed.Name}을 심고 {crop.GrowDays:0.#}일"));
                if (crop.Seed.Kind == material && crop.SeedChance > 0) Add(new CodexLine($"{crop.Name} 거두기", default, crop.SeedChance, crop.Seeds, crop.Seeds));
            }
            if (material.Fish is Biome water) Add(new CodexLine($"{BiomeMap.Name(water)}에서 낚시", default, note: material.FishAtNight ? "밤에만 잡힌다" : ""));
            if (material.PotCatch) Add(new CodexLine("통발"));
            foreach (var house in World.AnimalHouses)
                if (house.Product == material.Id) Add(new CodexLine($"{StationName(house.Tile)}에서 거두기"));
            return lines;
        }

        List<CodexLine> Dropped(CodexItem item, out string note)
        {
            note = "";
            if (From.TryGetValue(CodexRef.Of(item.Thing), out var named)) return named.OrderByDescending(l => l.Page.Kind == CodexKind.Boss).ThenByDescending(l => l.Percent).ToList();
            if (item.Gear is ItemBase gear)
            {
                if (gear.IsEliteUnique)
                {
                    note = "정예 대장으로 나왔을 때의 확률이다. 챔피언은 절반이다.";
                    float chance = UniqueChance(gear, gear.Slot == ItemSlot.Weapon);
                    return Monsters.Where(m => Leads(m) && DamageBands.Clamp(m.Band) == item.Band).Select(m => new CodexLine(m.Name, CodexRef.Of(m), chance, note: "정예")).ToList();
                }
                if (gear.IsLegendary || gear.Weight <= 0) return new List<CodexLine>();
                note = "장비가 나올 때 이 물건일 확률까지 곱한 값이다. 세계가 나아가면 모든 몬스터가 더 높은 단계를 떨어뜨린다.";
                return FromPool(m => m == null ? 1 : m.DropChance / 100f, level => ShareOfPool(gear, level)).OrderByDescending(l => l.Percent).ToList();
            }
            if (item.Rune is RuneDefinition rune)
            {
                note = "룬이 나올 때 이 룬일 확률까지 곱한 값이다.";
                return FromPool(m => m == null ? 1 : m.RuneChance / 100f, level => ShareOf(_loot.Runes, rune, r => r.Level, r => r.Weight, level)).OrderByDescending(l => l.Percent).ToList();
            }
            if (item.Consumable is ConsumableDefinition consumable)
            {
                note = "물약이 나올 때 이 물약일 확률까지 곱한 값이다.";
                return FromPool(m => m == null ? 1 : m.PotionChance / 100f, level => ShareOf(_loot.Consumables, consumable, c => c.Level, c => c.Weight, level)).OrderByDescending(l => l.Percent).ToList();
            }
            return new List<CodexLine>();
        }

        static bool Same(object thing, object other) => thing is MaterialDefinition material && other is MaterialDefinition kind ? material.Kind == kind.Kind : thing != null && ReferenceEquals(thing, other);

        List<CodexLine> Given(object thing)
        {
            var lines = new List<CodexLine>();
            if (_npcs == null) return lines;
            foreach (var entry in _npcs.Shop)
            {
                if (!Same(entry.Thing, thing) || entry.Buy <= 0) continue;
                var when = new List<string> { $"동전 {entry.Buy}" };
                if (entry.Hearts > 0) when.Add($"하트 {entry.Hearts}부터");
                if (entry.Daily) when.Add("날마다 바뀌는 물건");
                if (entry.OnlyOn != DayEvent.None) when.Add("특별한 날에만");
                if (entry.Biomes.Count > 0) when.Add(string.Join(", ", entry.Biomes.Select(BiomeMap.Name)));
                lines.Add(new CodexLine($"{entry.Npc?.Name ?? "떠돌이 상인"}에게서 사기", note: string.Join(" · ", when)));
            }
            foreach (var npc in _npcs.Npcs)
                foreach (var (hearts, gift, count) in npc.Gifts)
                    if (Same(gift, thing)) lines.Add(new CodexLine($"{npc.Name}의 선물", default, 0, count, count, $"하트 {hearts}"));
            return lines;
        }

        List<CodexLine> Found(CodexItem item)
        {
            var lines = new List<CodexLine>();
            var material = item.Material;
            void Add(string text, float percent = 0, int min = 1, int max = 1, string note = "")
            {
                if (lines.All(l => l.Text != text)) lines.Add(new CodexLine(text, default, percent, min, max, note));
            }
            foreach (var poi in _tiles?.Terrain?.Pois?.Pois ?? Array.Empty<PoiDefinition>())
                foreach (var reward in poi.Rewards)
                {
                    bool gives = reward.Kind switch
                    {
                        PoiRewardKind.Items => item.Gear != null && !item.Gear.IsLegendary && item.Gear.Weight > 0,
                        PoiRewardKind.Runes => item.Rune?.Weight > 0,
                        PoiRewardKind.Potions => item.Consumable?.Weight > 0,
                        PoiRewardKind.Coins => material?.Id == World.Coin,
                        PoiRewardKind.Material => material != null && material.Id == reward.Material,
                        PoiRewardKind.Ore => material != null && AllBiomes.Any(b => poi.For(b) && World.OreIn(b) == material.Id),
                        PoiRewardKind.Forage => material != null && World.ForageOf.Any(f => poi.For(f.Key) && f.Value == material.Id),
                        _ => false,
                    };
                    if (gives) Add(poi.Name, 0, item.IsPooled ? 1 : reward.Min, item.IsPooled ? 1 : reward.Max, item.IsPooled ? "그곳 단계에 맞는 것 가운데" : "");
                }
            if (item.Gear is ItemBase gear)
            {
                if (gear.IsLegendary && World.IsRiftSource(gear.Legendary))
                    Add("균열 디펜스 상자", RiftChance(gear), note: $"{RiftLevelText(gear.Legendary)} · 이기면 · 단계마다 {World.RiftLegendaryPerStage}%씩 오른다");
                else if (!gear.IsLegendary && gear.Weight > 0) Add("균열 디펜스 상자", note: "고급 이상");
            }
            if (item.Rune?.Weight > 0)
            {
                Add("균열 디펜스 상자");
                Add("낚시 보물 상자");
                Add("던전의 하루 첫 완주");
            }
            if (material == null) return lines;
            foreach (var (monster, chance) in material.Drops)
                if (monster == World.RiftTrophy) Add("균열 디펜스의 몬스터", chance * 0.5f, note: "어느 몬스터든");
            if (SkillSupports.KindOf(material) != null) Add("균열 디펜스 상자", note: "룬 대신 절반은 보조 수정");
            if (World.CallBands.Contains(material.Id)) Add("균열 디펜스 상자", note: $"이기면. {World.CallTwoFromStage}단계부터 2개");
            if (_loot.Cores.FirstOrDefault(c => c.Id == material.Id) is GearCore core)
            {
                if (!core.FromBoss)
                {
                    Add($"「{World.AffixName(core.Elite)}」 정예 대장", World.LeaderCoreChance);
                    Add($"「{World.AffixName(core.Elite)}」 챔피언", World.ChampionCoreChance, note: "셋 모두 따로 굴린다");
                }
                var cost = Combining.TradeFor(core, _forge, _loot);
                if (cost.Count > 0) Add("작업대의 [조합]에서 바꾸기", 100, note: string.Join(" + ", cost.Select(c => $"{c.Material.Name} {c.Count}")));
            }
            if (material.Id == Combining.Mark)
            {
                Add("정예 대장", 100, note: "싸운 사람마다 하나");
                Add("챔피언 무리의 마지막", 100, note: "싸운 사람마다 하나");
                Add("균열 디펜스 상자", 100, World.RiftMarks, World.RiftMarks, "이기면");
            }
            if (material.Id == World.Coin)
            {
                Add("낚시 보물 상자");
                Add("방어전 보상");
            }
            if (material.Id == World.Essence)
            {
                Add("장비 분해", note: "등급이 높을수록 많이 나온다");
                Add("방어전 보상");
            }
            foreach (var boss in _forge.Bosses)
                foreach (var (trophy, count) in _forge.SalvageOf(_forge.Of(boss.Id)[0].Item))
                    if (trophy == material) Add($"{boss.Name}의 장비 분해", 0, count, count, "정수와 함께 나온다");
            if (material.Id == "stardust_ore") Add(Place(_story, World.StarfallPlace), note: "별이 떨어진 뒤 깊은 던전과 심연의 금고에서도");
            if (material.Id == "orichalcum_ore") Add(Place(_story, World.GreatStarPlace), note: "큰 별이 떨어진 뒤 깊은 던전과 심연의 금고에서도");
            return lines;
        }

        static readonly Biome[] AllBiomes = (Biome[])Enum.GetValues(typeof(Biome));

        float RiftChance(ItemBase gear)
        {
            var weapons = _generator?.WeaponsOf(gear.Legendary);
            return weapons != null && weapons.Contains(gear) ? weapons.Max(w => w.LegendaryChance) / weapons.Count : gear.LegendaryChance;
        }

        // "레벨 45~54의 균열": which rifts a source's legendaries come from.
        static string RiftLevelText(string source)
        {
            var levels = Enumerable.Range(1, 99).Where(l => World.RiftSourceAt(l) == source).ToList();
            return levels.Count == 0 ? "" : levels[levels.Count - 1] == 99 ? $"레벨 {levels[0]}부터" : $"레벨 {levels[0]}~{levels[levels.Count - 1]}";
        }

        List<CodexLine> Rewarded(object thing)
        {
            var lines = new List<CodexLine>();
            void Add(string kind, string name, int count)
            {
                if (lines.All(l => l.Text != $"{kind}: {name}")) lines.Add(new CodexLine($"{kind}: {name}", default, 0, count, count));
            }
            foreach (var step in _story?.Steps ?? Array.Empty<StoryStep>())
                foreach (var reward in step.Rewards ?? Array.Empty<GoalReward>())
                    if (Same(reward.Thing, thing)) Add("이야기", step.Title, reward.Count);
            foreach (var quest in _story?.Quests ?? Array.Empty<QuestDefinition>())
                foreach (var stage in quest.Stages)
                    foreach (var reward in stage.Rewards ?? Array.Empty<GoalReward>())
                        if (Same(reward.Thing, thing)) Add("퀘스트", quest.Name, reward.Count);
            foreach (var goal in _guide?.Goals ?? Array.Empty<Goal>())
                foreach (var reward in goal.Rewards)
                    if (Same(reward.Thing, thing)) Add("목표", goal.Text, reward.Count);
            foreach (var request in _npcs?.Requests ?? Array.Empty<RequestDefinition>())
                foreach (var (given, count) in request.Rewards)
                    if (Same(given, thing)) Add("부탁", RequestName(request), count);
            if (thing is MaterialDefinition material)
                foreach (var deed in Records.Achievements)
                    foreach (var (given, count) in deed.Rewards)
                        if (given == material.Id) Add("업적", deed.Name, count);
            return lines;
        }

        static string RequestName(RequestDefinition request) => string.IsNullOrEmpty(request.Title) ? $"{request.Npc.Name}의 부탁" : $"{request.Npc.Name}, {request.Title}";

        // ---- What it is for ----

        public IReadOnlyList<CodexSection> Uses(CodexRef page)
        {
            if (_uses.TryGetValue(page, out var known)) return known;
            var sections = new List<CodexSection>();
            var item = Item(page);
            if (item != null)
            {
                sections.Add(new CodexSection("재료로 쓰기", item.Material == null ? new List<CodexLine>() : Makes(item.Material)));
                sections.Add(new CodexSection("쓰임", For(item)));
                sections.Add(new CodexSection("찾는 사람", Wanted(item.Thing)));
            }
            sections.RemoveAll(s => s.Lines.Count == 0);
            return _uses[page] = sections;
        }

        List<CodexLine> Makes(MaterialDefinition material)
        {
            var lines = new List<CodexLine>();
            foreach (var recipe in _loot.Recipes)
            {
                if (recipe.Hidden) continue;
                int need = recipe.Ingredients.Where(i => i.Material.Kind == material).Sum(i => i.Count);
                if (need > 0) lines.Add(Thing(MadeBy(recipe), 0, 1, 1, $"{need}개 들어감{(StationName(recipe.Station) is string at && at.Length > 0 ? $" · {at}" : "")}"));
            }
            // A boss's whole gear in one line, each boss's material going into nothing else like it.
            foreach (var boss in _forge.Bosses)
                if (_forge.TrophiesOf(boss.Id).Any(t => t.Material == material))
                    lines.Add(new CodexLine($"{boss.Name}의 장비 {_forge.Of(boss.Id).Count}가지", CodexRef.Of(boss), note: "작업대의 [보스 장비] · 쓰러뜨린 뒤 원하는 것을 골라 만든다"));
            return lines;
        }

        List<CodexLine> For(CodexItem item)
        {
            var lines = new List<CodexLine>();
            void Add(string text, CodexRef page = default, string note = "") => lines.Add(new CodexLine(text, page, note: note));
            if (item.Rune is RuneDefinition rune)
            {
                foreach (var word in _loot.Runewords)
                    if (word.Runes.Contains(rune)) Add($"룬워드 「{word.Name}」", note: $"{string.Join(" + ", word.Runes.Select(r => r.Name))} · {string.Join("·", word.Slots.Select(ItemText.SlotName))}");
                return lines;
            }
            if (!(item.Material is MaterialDefinition material)) return lines;
            foreach (var boss in _bosses)
                if (World.CallsBoss(boss, material.Id)) Add($"{boss.Name} 부르기", CodexRef.Of(boss), "쓰러뜨린 뒤 다시 부를 때 아레나에서 쓴다");
            if (_tiles?.CropFrom(material) is CropDefinition crop)
            {
                object grown = (object)crop.HarvestMaterial ?? crop.HarvestConsumable;
                Add($"심으면 {crop.Name}", CodexRef.Of(grown), $"{crop.GrowDays:0.#}일 · {crop.BiomeNames}");
            }
            if (Pets.ByEgg(material.Id) is PetDefinition pet) Add($"부화시키면 {pet.Name}", note: pet.Bonus);
            if (SkillSupports.KindOf(material) is SupportKind support) Add("스킬에 끼우는 보조 수정", note: SkillSupports.Describe(support));
            if (material.Places is TileType placed)
            {
                int made = _loot.Recipes.Count(r => r.Station == placed && !r.Hidden);
                Add("바닥에 놓아 쓴다", note: made > 0 ? $"여기서 {made}가지를 만든다" : "");
            }
            foreach (var (element, from, to) in World.EnchantsWith(material.Id))
                Add($"무기에 {StatText.TagNames(element)} 인첸트", note: $"무기 레벨 {(to > 0 ? $"{from}~{to}" : $"{from} 이상")} · 대장장이나 모루에서");
            if (_loot.Cores.FirstOrDefault(c => c.Id == material.Id) is GearCore core)
                foreach (var (name, effects) in new[] { ("무기", core.Weapon), ("방어구", core.Armor), ("장신구", core.Trinket) })
                    Add($"{name}에 넣기", note: string.Join(". ", effects.Select(e => e.Describe())));
            if (material.Id == Combining.Mark) Add("정예의 핵심과 바꾸기", note: $"작업대의 [조합] · {Combining.TradeMarks}개에 하나");
            foreach (var traded in _loot.Cores)
                if (traded.FromBoss && Combining.TradeFor(traded, _forge, _loot).FirstOrDefault(c => c.Material == material) is var (_, many) && many > 0)
                    Add($"바꾸기: {traded.Name}", CodexRef.Of(_loot.FindMaterial(traded.Id)), $"작업대의 [조합] · {many}개");
            if (material.Id == World.Essence) Add("장비 강화와 옵션 다시 굴리기, 무기 인첸트");
            if (_loot.Recipes.Any(r => r.Item != null && !r.Hidden && r.Ingredients.OrderByDescending(i => i.Count).First().Material == material)) Add("이 재료로 만든 장비 강화");
            if (material.Fuel > 0) Add("연료", note: $"{material.Fuel:0.#}초 탄다");
            if (material.Id == World.RiftShard) Add("균열 디펜스 열기", note: "단계가 높을수록 많이 든다");
            if (material.Id == World.RiftKey) Add("균열 디펜스 열기", note: $"예전 물건. 균열을 열 때 균열 조각 {World.ShardsPerKey}개로 바뀐다");
            if (material.Id == World.Coin) Add("상점에서 물건 사기");
            if (material.Id == World.Feed) Add("가축 먹이기");
            if (material.Id == World.Bait) Add("낚시 미끼");
            if (material.Id == World.Fertilizer) Add("밭에 뿌려 작물 품질 올리기");
            return lines;
        }

        List<CodexLine> Wanted(object thing)
        {
            var lines = new List<CodexLine>();
            void Add(string text, int count = 1, string note = "")
            {
                if (lines.All(l => l.Text != text)) lines.Add(new CodexLine(text, default, 0, count, count, note));
            }
            foreach (var step in _story?.Steps ?? Array.Empty<StoryStep>())
                if (Same((object)step.Material ?? step.Consumable, thing)) Add($"이야기: {step.Title}", step.Count);
            foreach (var quest in _story?.Quests ?? Array.Empty<QuestDefinition>())
                foreach (var stage in quest.Stages)
                    if (Same((object)stage.Material ?? stage.Consumable, thing)) Add($"퀘스트: {quest.Name}", stage.Count);
            if (_npcs == null) return lines;
            foreach (var request in _npcs.Requests)
                foreach (var (need, count) in request.Need)
                    if (Same(need, thing)) Add($"부탁: {RequestName(request)}", count);
            foreach (var npc in _npcs.Npcs)
            {
                if (npc.Loves.Any(l => Same(l, thing))) Add($"{npc.Name}에게 선물", note: "아주 좋아한다");
                else if (npc.Likes.Any(l => Same(l, thing))) Add($"{npc.Name}에게 선물", note: "좋아한다");
            }
            int price = _npcs.Shop.Where(e => Same(e.Thing, thing)).Select(e => e.Sell).DefaultIfEmpty(0).Max();
            if (price > 0) Add("상점에 팔기", note: $"동전 {price}");
            return lines;
        }
    }
}
