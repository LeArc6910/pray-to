using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // What a boss or an elite leaves that goes into a piece of gear (cores.csv, Docs/CraftingCombos.md 3절): one core to a
    // piece, and it does something else in a weapon, in armor and in jewelry. Its id is the material's.
    public sealed class GearCore
    {
        internal GearCore(string id, string name, string prefix, string from, int level, string color,
            IReadOnlyList<GearEffect> weapon, IReadOnlyList<GearEffect> armor, IReadOnlyList<GearEffect> trinket)
        {
            Id = id;
            Name = name;
            Prefix = prefix;
            From = from;
            Level = level;
            Color = color;
            Weapon = weapon;
            Armor = armor;
            Trinket = trinket;
            Elite = Enum.TryParse<RiftAffix>(from, out var affix) && Enum.IsDefined(typeof(RiftAffix), affix) ? affix : RiftAffix.None;
        }

        public string Id { get; }
        public string Name { get; }
        // Before the name of the piece it is in ("파수의 철 투구").
        public string Prefix { get; }
        // A boss's id, or the elite affix it comes from (Elite).
        public string From { get; }
        public RiftAffix Elite { get; }
        public bool FromBoss => Elite == RiftAffix.None;
        // Where it is first had, for the list's order only: a core itself has no level.
        public int Level { get; }
        // Its light, "#RRGGBB".
        public string Color { get; }
        public IReadOnlyList<GearEffect> Weapon { get; }
        public IReadOnlyList<GearEffect> Armor { get; }
        public IReadOnlyList<GearEffect> Trinket { get; }

        public IReadOnlyList<GearEffect> EffectsFor(SlotCategory category) => category switch
        {
            SlotCategory.Weapon => Weapon,
            SlotCategory.Armor => Armor,
            _ => Trinket,
        };

        // Keeps its wearer alive in this kind of piece: only one such core works on the whole body.
        public bool GuardsIn(SlotCategory category) => EffectsFor(category).Any(e => e.Guards);

        // Gear a core may go into: all but the hunting sets, which are had by wearing many (Docs/CraftingCombos.md 3.1),
        // and tools.
        public static bool Fits(ItemBase itemBase) =>
            itemBase != null && itemBase.Tool.Length == 0 && (itemBase.Set == null || itemBase.IsLegendary);
    }

    // Why a worn core does nothing now.
    public enum CoreState
    {
        On,
        // Another piece of its kind has the one that works.
        OtherPiece,
        // A guarding core works elsewhere on the body.
        OtherGuard,
        // In the spare weapon.
        Spare,
    }

    public readonly struct WornCore
    {
        public WornCore(Item item, CoreState state, Item instead)
        {
            Item = item;
            State = state;
            Instead = instead;
        }

        public Item Item { get; }
        public GearCore Core => Item.Core;
        public SlotCategory Category => Item.Base.Category;
        public CoreState State { get; }
        // The piece whose core works in its place, or null.
        public Item Instead { get; }
        public IReadOnlyList<GearEffect> Effects => Core.EffectsFor(Category);
    }

    public static class GearCores
    {
        // Every worn core and whether it works with this weapon in hand: one of a weapon, one of armor and one of jewelry,
        // the higher piece's first, and of those that guard only one.
        public static List<WornCore> Of(Equipment equipment, Item hand)
        {
            var found = new List<WornCore>();
            if (equipment == null) return found;
            var taken = new Dictionary<SlotCategory, Item>();
            Item guard = null;
            foreach (var item in equipment.Items.Where(i => i.Core != null).OrderByDescending(i => i.Level).ThenBy(i => Order(i.Base.Category)))
            {
                var category = item.Base.Category;
                if (category == SlotCategory.Weapon && item != hand) found.Add(new WornCore(item, CoreState.Spare, null));
                else if (taken.TryGetValue(category, out var other)) found.Add(new WornCore(item, CoreState.OtherPiece, other));
                else if (guard != null && item.Core.GuardsIn(category)) found.Add(new WornCore(item, CoreState.OtherGuard, guard));
                else
                {
                    taken[category] = item;
                    if (item.Core.GuardsIn(category)) guard = item;
                    found.Add(new WornCore(item, CoreState.On, null));
                }
            }
            return found;
        }

        // At the same level armor comes first, as what guards is mostly there.
        static int Order(SlotCategory category) => category switch
        {
            SlotCategory.Armor => 0,
            SlotCategory.Jewelry => 1,
            _ => 2,
        };

        public static string Why(WornCore worn) => worn.State switch
        {
            CoreState.OtherPiece => $"꺼짐: {ItemText.Name(worn.Instead)}의 핵심이 켜져 있다",
            CoreState.OtherGuard => $"꺼짐: 보호 핵심은 하나만 켜진다({ItemText.Name(worn.Instead)})",
            CoreState.Spare => "꺼짐: 손에 든 무기의 핵심만 켜진다",
            _ => "켜짐",
        };
    }
}
