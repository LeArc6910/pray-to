using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // What putting a core into gear takes (Docs/CraftingCombos.md 3.1, 5.4): into a piece made from a recipe in the same
    // go (a frame), or into one already had. A host and a client work it out alike from the sheets.
    public static class Combining
    {
        // Essence for each band of the gear (1 to 7).
        public const int EssencePerBand = 4;
        // A piece made with a core has this much of the base stats of its like from the recipe, and affixes as a rare.
        public const float Share = 1.15f;
        public const Rarity Made = Rarity.Rare;
        // The sure way to a core (5.1): so many fights' worth of a boss's own material, or so many marks of elites.
        public const int TradeFights = 6;
        public const int TradeMarks = 12;
        public const string Mark = "elite_mark";

        // The recipes a core may be made into: the metal gear of recipes.csv.
        public static bool IsFrame(Recipe recipe) =>
            recipe?.Item != null && recipe.Boss == null && !recipe.Hidden && GearCore.Fits(recipe.Item);

        public static List<Recipe> Frames(LootData loot) =>
            loot == null ? new List<Recipe>() : loot.Recipes.Where(IsFrame).GroupBy(r => r.Item).Select(g => g.First()).ToList();

        static MaterialDefinition Find(LootData loot, string id) => loot.Materials.FirstOrDefault(m => m.Id == id);

        static int BandOf(int level) => DamageBands.BandOfLevel(level);

        // To make the recipe's piece with the core in it.
        public static List<(MaterialDefinition Material, int Count)> CostOf(Recipe frame, GearCore core, LootData loot)
        {
            var cost = frame.Ingredients.ToList();
            Add(cost, Find(loot, World.Essence), EssencePerBand * BandOf(frame.Item.Level));
            Add(cost, Find(loot, core.Id), 1);
            return cost;
        }

        // To put it into a piece one has: a bar of its band besides.
        public static List<(MaterialDefinition Material, int Count)> CostOf(Item item, GearCore core, LootData loot)
        {
            var cost = new List<(MaterialDefinition, int)>();
            int band = BandOf(item.Level);
            Add(cost, Find(loot, DamageBands.TierNames[band - 1] + "_bar"), 1);
            Add(cost, Find(loot, World.Essence), EssencePerBand * band);
            Add(cost, Find(loot, core.Id), 1);
            return cost;
        }

        // To trade for the core itself; empty when nothing trades for it.
        public static List<(MaterialDefinition Material, int Count)> TradeFor(GearCore core, BossForge forge, LootData loot)
        {
            var cost = new List<(MaterialDefinition, int)>();
            if (core.FromBoss) foreach (var (material, count) in forge?.TrophiesOf(core.From) ?? Array.Empty<(MaterialDefinition, int)>()) Add(cost, material, count * TradeFights);
            else Add(cost, Find(loot, Mark), TradeMarks);
            return cost;
        }

        static void Add(List<(MaterialDefinition Material, int Count)> cost, MaterialDefinition material, int count)
        {
            if (material == null) return;
            int at = cost.FindIndex(c => c.Material == material);
            if (at < 0) cost.Add((material, count));
            else cost[at] = (material, cost[at].Count + count);
        }

        // Base stats as a piece made with a core has them.
        internal static List<Modifier> Raised(IEnumerable<Modifier> implicits) =>
            implicits.Select(m => new Modifier(m.Stat, m.Kind, (int)MathF.Round(m.Value * Share), m.Tags)).ToList();

        // Whether the core may go into the item: not the one it has already.
        public static bool Takes(Item item, GearCore core) => item != null && core != null && item.Core != core && GearCore.Fits(item.Base);

        // The item with the core in it, to show before it is done; the item itself is left as it is.
        public static Item With(Item item, GearCore core, LootData loot)
        {
            var copy = new Item(item.Base, item.Level, item.Rarity, item.Implicits, item.Affixes, item.Sockets.Count) { Id = item.Id, Upgrade = item.Upgrade, Enchant = item.Enchant, Core = core };
            for (int i = 0; i < item.Sockets.Count; i++)
                if (item.Sockets[i] != null) copy.TryInsertRune(i, item.Sockets[i], loot.Runewords);
            return copy;
        }

        // The middle of what the recipe's piece comes out as with the core, without its affixes.
        public static Item Sample(Recipe frame, GearCore core) =>
            new Item(frame.Item, frame.Item.Level, Made, Raised(frame.Item.Implicits.Select(r => new Modifier(r.Stat, r.Kind, (r.Min + r.Max) / 2, r.Tags))), Array.Empty<ItemAffix>(), 0) { Core = core };
    }
}
