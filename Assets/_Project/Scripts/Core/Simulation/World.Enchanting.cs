using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // The smith's enchants (Docs/ElementRework.md 4.4): an element put on a weapon, changed for another or taken off, at
    // an anvil or at the smith's stall. Every weapon is made plain; this is the one way it strikes as an element.
    public sealed partial class World
    {
        // What an element asks for, by the level of the weapon: each material from its level up. The first of each is had
        // in the first caves (or from the merchant), the later ones where weapons of that level are found.
        static readonly Dictionary<SkillTag, (int Level, string Material)[]> EnchantMaterials = new Dictionary<SkillTag, (int, string)[]>
        {
            [SkillTag.Fire] = new[] { (1, "torch"), (30, "obsidian_ore") },
            [SkillTag.Cold] = new[] { (1, "snow_cabbage_seed"), (10, "ice_crystal") },
            [SkillTag.Lightning] = new[] { (1, "copper_wire"), (10, "amber") },
            [SkillTag.Poison] = new[] { (1, "mushroom_spore"), (10, "glow_spore") },
            [SkillTag.Dark] = new[] { (1, "iron_ore"), (40, "void_ore") },
            [SkillTag.Holy] = new[] { (1, "copper_bar"), (20, "pearl"), (50, "star_shard") },
        };

        // By the ten levels of the weapon (1~9, 10~19 … 50 and up).
        static readonly int[] EnchantEssence = { 1, 2, 3, 4, 5, 6 };
        static readonly int[] EnchantCount = { 2, 3, 4, 5, 6, 8 };
        // Taking an enchant off.
        public const int DisenchantEssence = 1;

        // Weapons alone take one: not a pickaxe, nor anything worn.
        public static bool Enchantable(Item item) =>
            item != null && item.Base.Slot == ItemSlot.Weapon && !item.Base.IsPickaxe;

        // What putting the element on it costs, or for None, taking the one it has off. Null when that cannot be done: no
        // weapon, or it is so already.
        public static (int Essence, MaterialDefinition Material, int Count)? EnchantCost(Item item, SkillTag element, LootData loot)
        {
            if (!Enchantable(item) || item.Enchant == element) return null;
            if (element == SkillTag.None) return (DisenchantEssence, null, 0);
            if (!EnchantMaterials.TryGetValue(element, out var materials)) return null;
            string id = materials.Last(m => m.Level <= Math.Max(1, item.Base.Level)).Material;
            var material = loot?.FindMaterial(id);
            if (material == null) return null;
            int tier = Math.Min(item.Base.Level / 10, EnchantEssence.Length - 1);
            return (EnchantEssence[tier], material, EnchantCount[tier]);
        }

        // What a material is asked for: each element it puts on, and the weapon levels it does so at (To is 0 when there is
        // no end). For the codex.
        public static IEnumerable<(SkillTag Element, int From, int To)> EnchantsWith(string material)
        {
            foreach (var element in ElementOrder)
            {
                if (!EnchantMaterials.TryGetValue(element, out var materials)) continue;
                for (int i = 0; i < materials.Length; i++)
                    if (materials[i].Material == material) yield return (element, materials[i].Level, i + 1 < materials.Length ? materials[i + 1].Level - 1 : 0);
            }
        }

        // Before an anvil or the smith's stall, where the smith does it for them.
        public static bool NearSmith(TileMap map, Vec2 position) =>
            map != null && (map.Near(position, TileType.Anvil, StationReach) || map.Near(position, TileType.SmithStall, StationReach));

        // Puts the element on a worn or carried weapon in place of the one it has, or takes that off (None).
        public bool EnchantItem(int playerId, int itemId, SkillTag element)
        {
            var (player, item, worn) = Workable(playerId, itemId, smith: true);
            if (!(EnchantCost(item, element, Loot) is var (essence, material, count))) return false;
            essence = RefineCost(player, essence);
            if (player.Inventory.CountOf(EssenceMaterial) < essence || material != null && player.Inventory.CountOf(material) < count) return false;
            player.Inventory.TakeMaterial(EssenceMaterial, essence);
            if (material != null) player.Inventory.TakeMaterial(material, count);
            item.Enchant = element;
            Refined(player, worn);
            return true;
        }
    }
}
