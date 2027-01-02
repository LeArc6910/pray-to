using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // What the pages of the monsters and the bosses say: what each leaves as it falls, where it is met, what hurts it and how
    // it fights. The chances are the host's own (World.Loot.cs, World.Elites.cs).
    public sealed partial class Codex
    {
        readonly Dictionary<CodexRef, IReadOnlyList<CodexSection>> _drops = new Dictionary<CodexRef, IReadOnlyList<CodexSection>>();

        // What it leaves, the surest and the rarest told apart. Empty for a page that is not a monster's or a boss's.
        public IReadOnlyList<CodexSection> Drops(CodexRef page)
        {
            if (_drops.TryGetValue(page, out var known)) return known;
            var sections = new List<CodexSection>();
            if (_loot != null)
            {
                if (page.Kind == CodexKind.Monster && Monster(page.Id) is MonsterDefinition monster) MonsterDrops(monster, sections);
                else if (page.Kind == CodexKind.Boss && Boss(page.Id) is BossDefinition boss) BossDrops(boss, sections);
            }
            sections.RemoveAll(s => s.Lines.Count == 0);
            return _drops[page] = sections;
        }

        CodexLine Thing(object thing, float percent = 0, int min = 1, int max = 1, string note = "") =>
            new CodexLine(RequestDefinition.NameOf(thing), CodexRef.Of(thing), percent, min, max, note);

        CodexLine Thing(string material, float percent = 0, int min = 1, int max = 1, string note = "") =>
            _loot.FindMaterial(material) is MaterialDefinition found ? Thing(found, percent, min, max, note) : null;

        static CodexLine Gear(ItemBase gear, float percent, string note = "") => new CodexLine(gear.Name, CodexRef.Of(gear), percent, note: note, grade: gear.IsLegendary ? Rarity.Legendary : (Rarity?)null);

        static void Put(List<CodexLine> lines, CodexLine line)
        {
            if (line != null) lines.Add(line);
        }

        // "일반 70% · 고급 22% · 희귀 7% · 영웅 1%": how good a piece rolled at least this good comes out, before luck.
        string Chances(Rarity least = Rarity.Common, bool boss = false)
        {
            var share = new float[4];
            float all = Enumerable.Range(0, 4).Sum(r => _config.RuleFor((Rarity)r).Weight);
            float epic = boss ? _config.BossEpicPercent / 100f : 0;
            for (int r = 0; r < 4; r++) share[Math.Max(r, (int)least)] += _config.RuleFor((Rarity)r).Weight / all * (1 - epic);
            share[(int)Rarity.Epic] += epic;
            return string.Join(" · ", Enumerable.Range(0, 4).Where(r => share[r] > 0).Select(r => $"{ItemText.RarityName((Rarity)r)} {share[r] * 100:0.#}%"));
        }

        // The ordinary gear that comes at a level: one step of the sheet's (LootGenerator.BasesAt), which is one damage band.
        static CodexFilter GearAt(int level) => new CodexFilter { Band = DamageBands.BandOfLevel(level), Grade = CodexGrade.Ordinary };

        static string GearName(int level) => $"{DamageBands.BandNames[DamageBands.BandOfLevel(level) - 1]} 단계 장비";

        bool HasGear(int level) => _generator != null && _generator.BasesAt(level).Count > 0;
        bool HasRunes(int level) => _loot.Runes.Any(r => r.Level <= level && r.Weight > 0);
        bool HasPotions(int level) => _loot.Consumables.Any(c => c.Level <= level && c.Weight > 0);

        static CodexLine GearLine(int level, float percent, int count, string note) => new CodexLine(GearName(level), default, percent, count, count, note, GearAt(level));
        CodexLine RuneLine(int level, float percent, int count = 1) =>
            new CodexLine("룬", default, percent, count, count, $"레벨 {level}까지의 룬 가운데 하나", new CodexFilter { Category = CodexCategory.Rune });
        CodexLine PotionLine(int level, float percent, int count = 1) =>
            new CodexLine("물약", default, percent, count, count, $"레벨 {level}까지의 물약 가운데 하나", new CodexFilter { Category = CodexCategory.Consumable, Group = "물약" });

        void MonsterDrops(MonsterDefinition monster, List<CodexSection> sections)
        {
            int level = Math.Max(1, monster.Level);
            var own = new List<CodexLine>();
            // Its own things first: they are why one hunts it.
            foreach (var material in _loot.Materials)
                foreach (var (kind, chance) in material.Drops)
                    if (kind == monster.Id) own.Add(Thing(material, chance));
            if (monster.MaterialChance > 0) Put(own, Thing(monster.MaterialId, monster.MaterialChance));
            if (Pets.FromMonster(monster.Id) is PetDefinition pet) Put(own, Thing(pet.EggId, Pets.EggChance * 100, note: $"부화시키면 {pet.Name}"));
            if (monster.DropChance > 0 && HasGear(level)) own.Add(GearLine(level, monster.DropChance, 1, Chances()));
            if (monster.RuneChance > 0 && HasRunes(level)) own.Add(RuneLine(level, monster.RuneChance));
            if (monster.PotionChance > 0 && HasPotions(level)) own.Add(PotionLine(level, monster.PotionChance));
            int coins = level / World.CoinLevels;
            Put(own, Thing(World.Coin, World.CoinChance * 100, 1 + coins, 1 + 2 * coins));
            string share = monster.RewardPercent < 100 ? $"방에 무리로 모여 있는 것은 확률이 {monster.RewardPercent}%로 줄어든다. " : "";
            sections.Add(new CodexSection("떨어뜨리는 것", own, share + "보스를 쓰러뜨려 세계가 나아가면 장비·룬·물약은 더 높은 단계가 나온다."));

            if (!Leads(monster)) return;
            var elite = new List<CodexLine>();
            foreach (var line in EliteUniques(monster.Band, 1)) elite.Add(line);
            if (HasGear(level)) elite.Add(GearLine(level, 100, 1, Chances(Rarity.Rare)));
            if (HasPotions(level)) elite.Add(PotionLine(level, 100));
            if (HasRunes(level)) elite.Add(RuneLine(level, World.LeaderRuneChance * 100));
            if (_loot.Cores.Any(c => !c.FromBoss)) elite.Add(new CodexLine("정예의 핵심", default, World.LeaderCoreChance, note: "가진 접사의 것 가운데 하나. 작업대의 [조합]에서 장비에 넣는다"));
            if (_loot.FindMaterial(Combining.Mark) is MaterialDefinition mark) elite.Add(new CodexLine(mark.Name, default, 100, note: "정예의 핵심과 바꾼다"));
            Put(elite, Thing(World.Coin, 100, 2 * (1 + coins), 2 * (1 + 2 * coins)));
            sections.Add(new CodexSection("정예 대장으로 나왔을 때", elite,
                $"셋이 함께 나오는 정예(챔피언)는 고유 장비 확률이 절반이고, {World.ChampionItemChance * 100:0}%로 고급 이상 장비를 준다. 핵심은 챔피언마다 {World.ChampionCoreChance:0.#}%이고, 표식은 마지막 챔피언이 준다."));
        }

        // Whether it may lead an elite's camp: the one its pack would put first (World.LeaderKind).
        bool Leads(MonsterDefinition monster) => Leaders.Contains(monster);
        HashSet<MonsterDefinition> _leaders;
        HashSet<MonsterDefinition> Leaders => _leaders ??= new HashSet<MonsterDefinition>((_monsters?.Packs?.Packs ?? Array.Empty<PackDefinition>())
            .Where(p => p.Members.Count > 0).SelectMany(p => new[] { World.LeaderKind(p), World.LeaderKind(p, big: true) }));

        List<ItemBase> Uniques(int band, bool weapons) => _generator == null ? new List<ItemBase>()
            : (weapons ? _generator.WeaponsOf(ItemBase.EliteSource) : _generator.OthersOf(ItemBase.EliteSource)).Where(b => DamageBands.BandOfLevel(b.Level) == band).ToList();

        // The chance of each unique from an elite's leader (World.DropEliteUnique); a champion's is half.
        float UniqueChance(ItemBase unique, bool weapon)
        {
            var of = Uniques(DamageBands.BandOfLevel(unique.Level), weapon);
            return of.Count == 0 ? 0 : unique.LegendaryChance / of.Count * (weapon ? World.EliteWeaponShare : Math.Min(1, of.Count / (float)World.BandUniques));
        }

        IEnumerable<CodexLine> EliteUniques(int band, float rank)
        {
            foreach (bool weapon in new[] { false, true })
            {
                var of = Uniques(band, weapon);
                if (of.Count == 0) continue;
                yield return new CodexLine(weapon ? "고유 무기" : "고유 장비", default, of.Sum(b => UniqueChance(b, weapon)) * rank, note: $"{DamageBands.BandNames[DamageBands.Clamp(band) - 1]} 단계 {of.Count}가지 가운데 하나",
                    filter: new CodexFilter { Band = band, Grade = CodexGrade.Unique, Category = weapon ? CodexCategory.Weapon : CodexCategory.All }, grade: Rarity.Legendary);
            }
        }

        // A source's legendaries: each of the rest by its own chance, its weapons one roll between them.
        List<CodexLine> Legendaries(string source, float luck = 0)
        {
            var lines = new List<CodexLine>();
            if (_generator == null) return lines;
            foreach (var piece in _generator.OthersOf(source)) lines.Add(Gear(piece, piece.LegendaryChance + luck));
            var weapons = _generator.WeaponsOf(source);
            foreach (var weapon in weapons)
                lines.Add(Gear(weapon, (weapons[0].LegendaryChance + luck) / weapons.Count, weapons.Count > 1 ? $"무기 {weapons.Count}가지 가운데 하나가 {weapons[0].LegendaryChance + luck:0.#}%" : ""));
            return lines;
        }

        void BossDrops(BossDefinition boss, List<CodexSection> sections)
        {
            int level = boss.DropLevel;
            string awakened = boss.Awakenings > 0 || boss.Arena?.Calls.Count > 0 ? $" 다시 불러 각성시키면 한 단계마다 {World.AwakeningLegendaryPerStep:0.#}%씩 오른다." : "";
            sections.Add(new CodexSection("전설 장비", Legendaries(boss.Id), "싸운 사람마다 따로 굴린다." + awakened));
            var own = new List<CodexLine>();
            if (boss.MaterialCount > 0) Put(own, Thing(boss.MaterialId, 100, boss.MaterialCount, boss.MaterialCount));
            foreach (var one in new[] { boss, boss.Twin })
                if (one != null && one.HasTrophy) Put(own, Thing(one.TrophyId, 100, one.TrophyCount, one.TrophyCount));
            foreach (var one in new[] { boss, boss.Twin })
                if (one != null && _loot.Cores.FirstOrDefault(c => c.FromBoss && c.From == one.Id) is GearCore core)
                    Put(own, Thing(core.Id, World.BossCoreChance, note: "처음 쓰러뜨리면 반드시 하나. 각성시키면 더 자주 나온다"));
            if (boss.DropCount > 0 && HasGear(level)) own.Add(GearLine(level, 100, boss.DropCount, Chances(boss.DropRarity, boss: true)));
            if (boss.RuneCount > 0 && HasRunes(level)) own.Add(RuneLine(level, 100, boss.RuneCount));
            if (boss.PotionCount > 0 && HasPotions(level)) own.Add(PotionLine(level, 100, boss.PotionCount));
            int shards = World.ShardsForFighter(boss.Level);
            Put(own, Thing(World.RiftShard, 100, shards, shards));
            Put(own, Thing(World.Coin, 100, level * World.BossCoinsPerLevel, level * World.BossCoinsPerLevel));
            sections.Add(new CodexSection("쓰러뜨리면", own, "싸운 사람마다 이만큼씩 받는다."));
        }

        // ---- Where ----

        static string Place(StoryData story, string id)
        {
            string key = id?.Split(':')[0];
            return key == World.StarfallPlace ? $"별이 떨어진 곳({Names(World.StarfallBiomes)})"
                : key == World.GreatStarPlace ? $"큰 별이 떨어진 곳({Names(World.GreatStarBiomes)})"
                : story?.Place(key)?.Name;
        }

        // The heading a monster is listed under: the biome it lives in, or the first place it is met.
        readonly Dictionary<MonsterDefinition, string> _homes = new Dictionary<MonsterDefinition, string>();

        public string HomeOf(MonsterDefinition monster) => _homes.TryGetValue(monster, out string home) ? home : _homes[monster] = FindHome(monster);

        string FindHome(MonsterDefinition monster)
        {
            if (string.IsNullOrEmpty(monster.Place) && (monster.Biome != null || monster.Weight > 0)) return BiomeMap.Name(monster.Biome ?? Biome.Cave);
            return Where(CodexRef.Of(monster)).Select(l => l.Text).FirstOrDefault() ?? "";
        }

        static string Names(IEnumerable<Biome> biomes) => string.Join("·", biomes.Select(BiomeMap.Name));

        // Where it is met. The bosses of the caves' own arenas stand in the order of the sheet (WorldGenerator.Arenas).
        static readonly Biome[] CaveArenaBiomes = { Biome.Cave, Biome.Crystal, Biome.Lava, Biome.Abyss, Biome.Lake, Biome.Sand };

        public IReadOnlyList<CodexLine> Where(CodexRef page)
        {
            var lines = new List<CodexLine>();
            void Add(string text, CodexRef to = default, string note = "")
            {
                if (!string.IsNullOrEmpty(text) && lines.All(l => l.Text != text)) lines.Add(new CodexLine(text, to, note: note));
            }
            if (page.Kind == CodexKind.Monster && Monster(page.Id) is MonsterDefinition monster)
            {
                var packs = (_monsters.Packs?.Packs ?? Array.Empty<PackDefinition>()).Where(p => p.Members.Any(m => m.Monster == monster)).ToList();
                foreach (var pack in packs.Where(p => p.Place != null && p.Place.Length > 0)) Add(Place(_story, pack.Place));
                if (!string.IsNullOrEmpty(monster.Place)) Add(Place(_story, monster.Place));
                var biomes = packs.Where(p => string.IsNullOrEmpty(p.Place)).Select(p => p.Biome ?? Biome.Cave).ToList();
                if (monster.Weight > 0 && string.IsNullOrEmpty(monster.Place)) biomes.Add(monster.Biome ?? Biome.Cave);
                foreach (var biome in biomes.Distinct()) Add(BiomeMap.Name(biome));
                foreach (var dungeon in _tiles?.Terrain.Dungeons.Dungeons ?? Array.Empty<DungeonDefinition>())
                    if (dungeon.Boss == monster.Id) Add(dungeon.Biome is Biome at ? dungeon.NameFor(at) : dungeon.Name, note: "던전 끝의 우두머리");
                foreach (var boss in _bosses)
                    if (Casts(boss).Any(a => a.Summon == monster) || boss.Interlude?.What == monster.Id) Add(boss.Name, CodexRef.Of(boss), "싸우는 동안 부른다. 이때 나온 것은 아무것도 주지 않는다");
                foreach (var other in Monsters)
                {
                    if (other == monster) continue;
                    if (other.Attacks.Any(a => a.Summon == monster)) Add(other.Name, CodexRef.Of(other), "동료로 부른다. 불려 나온 것은 아무것도 주지 않는다");
                    else if (other.Trait(MonsterTraitKind.Shed) is MonsterTrait shed && shed.Arguments[0] == monster.Id) Add(other.Name, CodexRef.Of(other), "때리면 몸에서 떨어져 나온다");
                    else if (other.Trait(MonsterTraitKind.Split) is MonsterTrait split && split.Arguments.Count > 1 && split.Arguments[1] == monster.Id) Add(other.Name, CodexRef.Of(other), "쓰러지면 갈라져 나온다");
                }
                var rifts = World.RiftLevels.Select(l => l.Level).Where(l => World.RiftDefenseKinds(_monsters.Monsters, l).Contains(monster)).ToList();
                if (rifts.Count > 0) Add("균열 디펜스", note: $"레벨 {(rifts.Count == 1 ? $"{rifts[0]}" : $"{rifts[0]}~{rifts[rifts.Count - 1]}")} 균열. 재료와 동전은 절반만 주고 장비는 끝의 상자에서 나온다");
            }
            else if (page.Kind == CodexKind.Boss && Boss(page.Id) is BossDefinition boss)
            {
                if (boss.GatePlace != null) Add(Place(_story, boss.GatePlace), note: "이곳의 문으로 들어가 만난다");
                else if (boss.GateBiome is Biome gate) Add(BiomeMap.Name(gate), note: "깊은 방에 있는 문으로 들어가 만난다");
                else if (!string.IsNullOrEmpty(boss.Place)) Add(Place(_story, boss.Place), note: "곁에 있는 아레나");
                else
                {
                    int nth = CaveBosses().IndexOf(boss);
                    if (nth >= 0 && nth < CaveArenaBiomes.Length) Add(BiomeMap.Name(CaveArenaBiomes[nth]), note: "지도의 붉은 고리가 아레나");
                }
            }
            return lines;
        }

        // In the sheet's order, as the host places them: _bosses is by level.
        List<BossDefinition> CaveBosses() => _order.Where(b => b.Place == null).ToList();

        static IEnumerable<BossAttack> Casts(BossDefinition boss) => boss.Twin == null ? boss.Attacks : boss.Attacks.Concat(boss.Twin.Attacks);

        // What calls a boss back once it has been felled (arenas.csv call), a page each.
        public IReadOnlyList<CodexLine> CalledBy(BossDefinition boss) =>
            (boss.Arena?.Calls ?? Array.Empty<string>()).Select(c => Thing(c)).Where(l => l != null).ToList();

        // ---- What hurts it ----

        // Every element there is with what share less it takes of it: under 0 it is weak to it.
        public IReadOnlyList<(SkillTag Element, int Resist)> Elements(CodexRef page)
        {
            var resists = page.Kind == CodexKind.Monster ? Monster(page.Id)?.Resists : page.Kind == CodexKind.Boss ? Boss(page.Id)?.Resists : null;
            return World.ElementOrder.Select(e => (e, (resists ?? ElementResists.None).Of(e))).ToList();
        }

        // The elements whose effect on it the player has found out (Records.ElementsKnown).
        public SkillTag ElementsKnown(CodexRef page, IReadOnlyDictionary<(RecordKind Kind, string Id), int> records) =>
            Monster(page.Id) is MonsterDefinition monster && page.Kind == CodexKind.Monster ? Records.ElementsKnown(records, monster)
            : Boss(page.Id) is BossDefinition boss && page.Kind == CodexKind.Boss ? Records.ElementsKnown(records, boss)
            : SkillTag.None;

        public SkillTag ElementOf(CodexRef page) => page.Kind == CodexKind.Monster ? Monster(page.Id)?.Element ?? SkillTag.None : Boss(page.Id)?.Element ?? SkillTag.None;

        // ---- How to fight it ----

        public static string RoleName(MonsterRole role) => role switch
        {
            MonsterRole.Swarm => "떼로 몰려드는",
            MonsterRole.Bruiser => "앞장서 싸우는",
            MonsterRole.Shooter => "멀리서 쏘는",
            MonsterRole.Support => "무리를 돕는",
            MonsterRole.Heavy => "크고 단단한",
            _ => "",
        };

        // What to do about it, line by line: the potion against its element, its body, then each of its attacks.
        public IReadOnlyList<CodexLine> Tactics(CodexRef page)
        {
            var lines = new List<CodexLine>();
            void Say(string text, string note = "") => lines.Add(new CodexLine(text, note: note));
            // What is drunk against its element: first, for a boss's list is long and folded.
            var element = ElementOf(page);
            foreach (var tonic in Items.Where(i => i.Consumable?.IsTonic == true && i.Consumable.Buff.Any(m => m.Stat == StatType.Resistance && (m.Tags & element) != 0)))
                lines.Add(new CodexLine($"{StatText.TagNames(element)} 공격 대비: {tonic.Name}", tonic.Page));
            if (page.Kind == CodexKind.Monster && Monster(page.Id) is MonsterDefinition monster)
            {
                foreach (var trait in monster.Traits)
                    if (TraitText(trait) is string said && said.Length > 0) Say(said);
                foreach (var attack in monster.Attacks) Say(attack.Name, AttackText(attack));
                if (monster.Attacks.Count == 0)
                    Say(monster.Behavior switch
                    {
                        MonsterBehavior.Ranged => "거리를 두고 쏜다. 옆으로 비키며 다가간다",
                        MonsterBehavior.Charge => "길을 표시하고 곧게 돌진한다. 옆으로 비킨다",
                        _ => "다가와 친다. 몸을 움츠릴 때 물러난다",
                    });
            }
            else if (page.Kind == CodexKind.Boss && Boss(page.Id) is BossDefinition boss)
            {
                if (_guide != null)
                    foreach (var goal in _guide.Goals)
                        if (goal.Hint.Length > 0 && goal.Conditions.Any(c => c.Kind == "boss" && c.Id == boss.Id)) Say(goal.Hint);
                if (boss.PhaseCount > 1) Say($"생명력이 {string.Join(", ", boss.Thresholds.Select(t => $"{t}%"))} 아래로 내려갈 때마다 공격이 달라진다");
                var told = new HashSet<string>();
                foreach (var attack in Casts(boss))
                {
                    if (attack.AwakenFrom > 0 || attack.Name.Length == 0 || !told.Add(attack.Name)) continue;
                    Say(attack.Name, AttackText(boss, attack));
                }
            }
            return lines;
        }

        string TraitText(MonsterTrait trait)
        {
            string Kind(int at) => trait.Arguments.Count > at ? Monster(trait.Arguments[at])?.Name ?? "" : "";
            switch (trait.Kind)
            {
                case MonsterTraitKind.Split: return Kind(1).Length > 0 ? $"쓰러지면 {Kind(1)} {trait.Number(0, 2):0}마리로 갈라진다" : $"쓰러지면 작은 것 {trait.Number(0, 2):0}마리로 갈라진다";
                case MonsterTraitKind.Guard: return trait.Number(0, 0) >= 360 ? "온몸이 단단해 피해를 적게 받는다" : "앞쪽이 단단하다. 옆이나 뒤로 돌아가 때린다";
                case MonsterTraitKind.Trail: return "지나간 자리가 위험하다. 뒤를 밟지 않는다";
                case MonsterTraitKind.Aura: return $"같은 것끼리 {trait.Number(1, 1.5f):0.#}칸 안에 모이면 피해를 {trait.Number(2, 0):0}% 덜 받는다. 떼어 놓고 때린다";
                case MonsterTraitKind.Deathburst: return "쓰러진 자리가 번쩍인 뒤 터져 파편이 날아간다. 마무리하고 바로 물러난다";
                case MonsterTraitKind.Deathcloud: return "쓰러진 자리에 구름이 남는다. 그 안에서 싸우지 않는다";
                case MonsterTraitKind.Rooted: return "자리에서 움직이지 않는다. 멀리서 때리기 좋다";
                case MonsterTraitKind.Burrowed: return "땅속에 있는 동안은 맞지 않는다. 공격하고 올라와 있는 잠깐을 노린다";
                case MonsterTraitKind.Orbit: return "둘레를 돌며 틈을 노린다. 다가올 때 받아친다";
                case MonsterTraitKind.Stagger: return $"돌진하다 벽에 부딪히면 어지러워져 피해를 {World.StaggerMore:0.#}배로 받는다. 벽을 등지고 피한다";
                case MonsterTraitKind.Turn: return "몸을 천천히 돌린다. 둘레를 돌며 뒤에서 때린다";
                case MonsterTraitKind.Fearlight: return "빛을 무서워한다. 횃불이나 등불 곁에서 싸운다";
                case MonsterTraitKind.Shed: return $"생명력이 {trait.Number(1, 0):0}% 줄 때마다 {Kind(0)} 하나가 떨어져 나온다";
                case MonsterTraitKind.Dormant: return "멈춰 있다가 가까이 가면 깨어난다. 먼저 칠 기회가 있다";
                case MonsterTraitKind.Mimic: return "다른 것인 척 숨어 있다가 가까이 오면 덮친다";
                case MonsterTraitKind.Reflect: return "앞에서 쏜 것을 되돌려 보낸다. 뒤에서 쏘거나 다가가 때린다";
                case MonsterTraitKind.Prism: return "빛줄기를 꺾어 다른 쪽으로 보낸다. 곁에 서 있지 않는다";
                case MonsterTraitKind.Shore: return "물가를 떠나지 않는다. 물에서 떨어진 곳으로 끌어낸다";
                default: return "";
            }
        }

        static string TellText(Tell tell, bool boss) => tell switch
        {
            Tell.Dash => "길을 표시하고 돌진한다. 길 옆으로 비킨다",
            Tell.Gather => "금빛 원에 함께 모여 나눠 맞는다",
            Tell.Barrage => boss ? "바닥 표시 없이 탄을 쏟는다. 탄 사이로 계속 움직인다" : "탄을 쏜다. 옆으로 움직인다",
            Tell.Call => "동료를 부른다. 먼저 정리한다",
            _ => "바닥의 붉은 표시에서 벗어난다",
        };

        string AttackText(MonsterAttack attack)
        {
            string text = attack.Shape switch
            {
                MonsterAttackShape.Strike => "코앞을 친다. 몸을 움츠릴 때 물러난다",
                MonsterAttackShape.Thrust or MonsterAttackShape.Beam => "곧게 뻗는다. 옆으로 비킨다",
                MonsterAttackShape.Lob => "머리 위로 던진다. 떨어질 자리에서 벗어난다",
                MonsterAttackShape.Boomerang => "던진 것이 되돌아온다. 돌아올 때까지 길을 비운다",
                MonsterAttackShape.Bounce => "벽에 튕긴다. 벽에서 떨어진다",
                MonsterAttackShape.Ambush or MonsterAttackShape.Burrow => "땅속에서 솟는다. 발밑이 들썩이면 비킨다",
                MonsterAttackShape.Blink => attack.Behind ? "뒤로 순간이동해 친다. 사라지면 자리를 옮긴다" : "순간이동한다",
                MonsterAttackShape.Pull => "끌어당긴다. 끌려간 뒤의 공격에 대비한다",
                MonsterAttackShape.Push => "밀어낸다. 등 뒤의 불이나 벽을 살핀다",
                MonsterAttackShape.Mine => "밟으면 터지는 것을 깐다. 밟지 않는다",
                MonsterAttackShape.Explode => "부풀었다가 터진다. 바로 물러난다",
                MonsterAttackShape.Summon => attack.Summon != null ? $"{attack.Summon.Name} 부르기. 부르는 동안 끊거나 먼저 정리한다" : "동료를 부른다",
                MonsterAttackShape.Mend => "다친 동료를 고친다. 먼저 잡는다",
                MonsterAttackShape.Empower => "동료를 강하게 한다. 먼저 잡는다",
                _ => TellText(attack.Tell, false),
            };
            if (attack.Warning == AttackWarning.Hidden) text += ". 표시가 없으니 몸짓을 본다";
            string leaves = (attack.Effect switch
            {
                HitEffect.Root => "묶임",
                HitEffect.Venom => "중독",
                HitEffect.Chill => "느려짐",
                HitEffect.Push => "밀려남",
                _ => "",
            });
            if (leaves.Length > 0) text += $" · 맞으면 {leaves}";
            if (attack.Pool != MonsterPool.None) text += " · 맞은 자리에 장판이 남는다";
            if (attack.HealthBelow > 0) text += $" · 생명력 {attack.HealthBelow}% 아래에서";
            return text;
        }

        string AttackText(BossDefinition boss, BossAttack attack)
        {
            string text = attack.Warning switch
            {
                AttackWarning.Near => "붉은 표시. 가까이 붙을수록 덜 아프다",
                AttackWarning.Far => "푸른 표시. 멀리 떨어질수록 덜 아프다",
                AttackWarning.Hidden => "표시가 없다. 몸짓을 보고 피한다",
                _ => attack.Summon != null ? $"{attack.Summon.Name} 부르기. 먼저 정리한다" : TellText(World.TellOf(attack.Shape), true),
            };
            if (attack.Warning == AttackWarning.Strong || attack.Doom) text = "필살기. " + text;
            if (attack.Phases.Count > 0 && boss.PhaseCount > 1) text += $" · {string.Join("·", attack.Phases.Select(p => p))}단계";
            return text;
        }
    }
}
