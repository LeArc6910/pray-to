using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // One piece a boss drops, as it is made at a workbench from what that boss leaves.
    public sealed class BossGear
    {
        internal BossGear(BossDefinition boss, Recipe recipe)
        {
            Boss = boss;
            Recipe = recipe;
        }

        public BossDefinition Boss { get; }
        public Recipe Recipe { get; }
        public ItemBase Item => Recipe.Item;
    }

    // Boss gear made for certain (Docs/CraftingCombos.md 4.2): whoever has beaten a boss makes any of its pieces at a
    // workbench for so many fights' worth of its material, the metal such a piece takes and essence. The price is worked
    // out from the sheets, not written in recipes.csv: a piece with a row there would be upgraded with metal
    // (World.UpgradeCost), and these stay as they drop. A host and a client list them alike, so a number stands for one.
    public sealed class BossForge
    {
        // Fights' worth of the boss's material: for armour and accessories, for a weapon, and what breaking a piece gives back.
        public const int ArmorFights = 10;
        public const int WeaponFights = 15;
        public const int SalvageFights = 2;
        // Essence for each band of the gear (1 to 7).
        public const int EssencePerBand = 4;

        readonly Dictionary<string, List<BossGear>> _byBoss = new Dictionary<string, List<BossGear>>();
        readonly Dictionary<string, IReadOnlyList<(MaterialDefinition Material, int Count)>> _trophies = new Dictionary<string, IReadOnlyList<(MaterialDefinition, int)>>();
        readonly Dictionary<string, (BossDefinition Boss, MaterialDefinition Material, int Count)> _own = new Dictionary<string, (BossDefinition, MaterialDefinition, int)>();
        readonly List<BossDefinition> _bosses = new List<BossDefinition>();
        readonly Dictionary<Recipe, int> _index = new Dictionary<Recipe, int>();

        public BossForge(LootData loot, BossData bosses) : this(loot, bosses?.Bosses)
        {
        }

        public BossForge(LootData loot, IEnumerable<BossDefinition> bosses)
        {
            var all = new List<BossGear>();
            var errors = new List<string>();
            All = all;
            Errors = errors;
            if (loot == null || bosses == null) return;
            // null for one the sheet does not have, where LootData.FindMaterial throws.
            MaterialDefinition Find(string id) => loot.Materials.FirstOrDefault(m => m.Id == id);
            var essence = Find(World.Essence);
            foreach (var boss in bosses.Where(b => !b.IsSecond).Distinct())
            {
                // A pair leaves what each of the two leaves.
                var trophies = new List<(MaterialDefinition, int)>();
                foreach (var one in new[] { boss, boss.Twin })
                    if (one != null && one.TrophyCount > 0)
                    {
                        var material = Find(one.TrophyId);
                        if (material == null) errors.Add($"bosses.csv: '{one.Id}'의 재료 '{one.TrophyId}'가 materials.csv에 없습니다.");
                        else
                        {
                            trophies.Add((material, one.TrophyCount));
                            _own[one.Id] = (one, material, one.TrophyCount);
                        }
                    }
                if (trophies.Count == 0) continue;
                _trophies[boss.Id] = trophies;
                foreach (var item in loot.Bases.Where(b => b.Legendary == boss.Id && !b.IsHidden))
                {
                    int band = DamageBands.BandOfLevel(item.Level);
                    int fights = item.Slot == ItemSlot.Weapon ? WeaponFights : ArmorFights;
                    var takes = trophies.Select(t => (t.Item1, t.Item2 * fights)).ToList();
                    var metal = Find(DamageBands.TierNames[band - 1] + "_bar");
                    if (metal != null) takes.Add((metal, Bars(item)));
                    if (essence != null) takes.Add((essence, EssencePerBand * band));
                    var gear = new BossGear(boss, new Recipe($"{boss.Id}:{item.Id}", item, null, null, 1, takes, TileType.Workbench) { Boss = boss.Id });
                    if (!_byBoss.TryGetValue(boss.Id, out var own))
                    {
                        _byBoss[boss.Id] = own = new List<BossGear>();
                        _bosses.Add(boss);
                    }
                    own.Add(gear);
                    _index[gear.Recipe] = all.Count;
                    all.Add(gear);
                }
            }
        }

        // Every piece, boss by boss in the order of the sheets.
        public IReadOnlyList<BossGear> All { get; }
        // The bosses that have any.
        public IReadOnlyList<BossDefinition> Bosses => _bosses;
        public IReadOnlyList<string> Errors { get; }

        public IReadOnlyList<BossGear> Of(string bossId) => bossId != null && _byBoss.TryGetValue(bossId, out var own) ? own : (IReadOnlyList<BossGear>)Array.Empty<BossGear>();

        // What one fight with the boss leaves each fighter of its own material (two kinds for a pair).
        public IReadOnlyList<(MaterialDefinition Material, int Count)> TrophiesOf(string bossId) =>
            bossId != null && _trophies.TryGetValue(bossId, out var trophies) ? trophies : Array.Empty<(MaterialDefinition, int)>();

        // What one fight leaves of this one's own material: one of a pair has its own (Combining.TradeFor).
        public (MaterialDefinition Material, int Count)? OwnTrophyOf(string bossId) =>
            bossId != null && _own.TryGetValue(bossId, out var own) ? (own.Material, own.Count) : ((MaterialDefinition, int)?)null;

        // A boss by its id, either of a pair; null for one that leaves nothing of its own.
        public BossDefinition BossOf(string bossId) => bossId != null && _own.TryGetValue(bossId, out var own) ? own.Boss : null;

        // What breaking a boss's piece down gives besides the essence; nothing for any other gear.
        public IReadOnlyList<(MaterialDefinition Material, int Count)> SalvageOf(ItemBase item) =>
            TrophiesOf(item?.Legendary).Select(t => (t.Material, t.Count * SalvageFights)).ToList();

        // Where the piece stands in All, or -1 for a recipe of the sheet.
        public int IndexOf(Recipe recipe) => recipe != null && _index.TryGetValue(recipe, out int index) ? index : -1;

        // The metal in a piece: what recipes.csv takes for one of its slot in every band.
        public static int Bars(ItemBase item)
        {
            switch (item.Slot)
            {
                case ItemSlot.Weapon: return item.Kind?.Id == "greatsword" || item.Kind?.Id == "hammer" ? 6 : 4;
                case ItemSlot.Chest: return 5;
                case ItemSlot.Shield: return 4;
                default: return 3;
            }
        }
    }
}
