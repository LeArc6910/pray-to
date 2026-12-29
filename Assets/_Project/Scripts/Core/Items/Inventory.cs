using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // A player's bag: up to Capacity items, and runes, consumables and materials counted by kind. Every thing in the bag
    // sits in a numbered slot of a fixed grid (Layout): gear one per slot, a stack of one kind in one slot. Slots
    // are drawn ahead of time, so the player can move things between them, and empty slots stay where they are when
    // something leaves. The host owns the layout; clients get it with the bag (ItemCodec.WriteBag).
    public sealed class Inventory
    {
        public const int Capacity = 24;

        // The grid the bag shows. Grows a row at a time only when more kinds of things are carried than this, so a
        // pickup is never lost for want of a slot.
        public const int Slots = 40;
        public const int RowSlots = 8;

        readonly List<Item> _items = new List<Item>();
        readonly Dictionary<RuneDefinition, int> _runes = new Dictionary<RuneDefinition, int>();
        readonly Dictionary<ConsumableDefinition, int> _consumables = new Dictionary<ConsumableDefinition, int>();
        readonly Dictionary<MaterialDefinition, int> _materials = new Dictionary<MaterialDefinition, int>();
        readonly List<object> _slots = Enumerable.Repeat<object>(null, Slots).ToList();

        public IReadOnlyList<Item> Items => _items;
        public IReadOnlyDictionary<RuneDefinition, int> Runes => _runes;
        public IReadOnlyDictionary<ConsumableDefinition, int> Consumables => _consumables;
        public IReadOnlyDictionary<MaterialDefinition, int> Materials => _materials;
        public bool IsFull => _items.Count >= Capacity;

        // What is in each slot: an Item, a RuneDefinition, a ConsumableDefinition or a MaterialDefinition, or null
        // for an empty slot. Always at least Slots long.
        public IReadOnlyList<object> Layout => _slots;

        public int SlotOf(object thing)
        {
            if (thing == null) return -1;
            for (int i = 0; i < _slots.Count; i++)
                if (ReferenceEquals(_slots[i], thing)) return i;
            return -1;
        }

        public object At(int slot) => slot >= 0 && slot < _slots.Count ? _slots[slot] : null;

        public int FirstEmpty()
        {
            int index = _slots.IndexOf(null);
            return index >= 0 ? index : _slots.Count;
        }

        public bool TryAdd(Item item) => TryAdd(item, -1);

        // Adds the item to the slot at, when that slot is empty, or else to the first empty slot.
        public bool TryAdd(Item item, int at)
        {
            if (IsFull || item == null) return false;
            _items.Add(item);
            Place(item, at);
            return true;
        }

        // Adds the item past Capacity when it must be: gear that came off by a rule of the game (a shield whose wearer
        // is no knight any more) or out of a save is never lost. A bag over Capacity takes nothing more in till it is
        // under it again.
        public void Restore(Item item)
        {
            if (item == null) return;
            _items.Add(item);
            Place(item, -1);
        }

        public Item Find(int id) => _items.FirstOrDefault(item => item.Id == id);

        // Moves what is in slot from to slot to: into it when it is empty, or trading places with what is there.
        // False when from is empty or either slot is outside the grid.
        public bool Move(int from, int to)
        {
            if (from < 0 || from >= _slots.Count || to < 0 || to >= _slots.Count || from == to) return false;
            if (_slots[from] == null) return false;
            (_slots[from], _slots[to]) = (_slots[to], _slots[from]);
            Trim();
            return true;
        }

        // Puts things back in the slots a layout names (a save or the host's bag). Things the layout names that are
        // not carried are skipped, and things it leaves out go to the first empty slots, in the order gear,
        // consumables, runes, materials: an old save without a layout fills the grid that way.
        public void Arrange(IReadOnlyList<object> layout)
        {
            for (int i = 0; i < _slots.Count; i++) _slots[i] = null;
            if (layout != null)
            {
                var placed = new HashSet<object>(ReferenceComparer.Instance);
                for (int i = 0; i < layout.Count; i++)
                {
                    var thing = layout[i];
                    if (thing == null || !Holds(thing) || !placed.Add(thing)) continue;
                    while (_slots.Count <= i) _slots.Add(null);
                    _slots[i] = thing;
                }
            }
            foreach (var thing in Everything())
                if (SlotOf(thing) < 0) Place(thing, -1);
            Trim();
        }

        // The bag in order and packed from the first slot: gear by slot (weapon first), then the higher level, rarity
        // and upgrade first, then by name; then consumables, runes and materials by name. Stacks of one kind are
        // already one slot each. A stable sort, so items alike keep their order.
        public void Sort()
        {
            var sorted = _items
                .OrderBy(item => item.Base.Slot)
                .ThenByDescending(item => item.Level)
                .ThenByDescending(item => item.Rarity)
                .ThenByDescending(item => item.Upgrade)
                .ThenBy(item => item.Base.Id, StringComparer.Ordinal)
                .ToList();
            _items.Clear();
            _items.AddRange(sorted);
            var order = new List<object>(sorted);
            order.AddRange(_consumables.Keys.OrderBy(c => c.Level).ThenBy(c => c.Id, StringComparer.Ordinal));
            order.AddRange(_runes.Keys.OrderBy(r => r.Level).ThenBy(r => r.Id, StringComparer.Ordinal));
            order.AddRange(_materials.Keys
                .OrderBy(m => m.Kind.Id, StringComparer.Ordinal)
                .ThenBy(m => m.Quality));
            for (int i = 0; i < _slots.Count; i++) _slots[i] = i < order.Count ? order[i] : null;
            for (int i = _slots.Count; i < order.Count; i++) _slots.Add(order[i]);
            Trim();
        }

        public bool Remove(Item item)
        {
            if (!_items.Remove(item)) return false;
            Vacate(item);
            return true;
        }

        // Puts replacement where item was, in the list and in its slot, so equipping something keeps the bag's order.
        public void Replace(Item item, Item replacement)
        {
            int index = _items.IndexOf(item);
            if (index < 0) return;
            int slot = SlotOf(item);
            if (replacement == null)
            {
                _items.RemoveAt(index);
                Vacate(item);
                return;
            }
            _items[index] = replacement;
            if (slot >= 0) _slots[slot] = replacement;
            else Place(replacement, -1);
        }

        public int CountOf(RuneDefinition rune) => _runes.TryGetValue(rune, out int count) ? count : 0;

        public void AddRune(RuneDefinition rune, int count = 1)
        {
            if (count <= 0) return;
            bool fresh = !_runes.ContainsKey(rune);
            _runes[rune] = CountOf(rune) + count;
            if (fresh) Place(rune, -1);
        }

        public bool TakeRune(RuneDefinition rune)
        {
            int count = CountOf(rune);
            if (count == 0) return false;
            if (count == 1)
            {
                _runes.Remove(rune);
                Vacate(rune);
            }
            else _runes[rune] = count - 1;
            return true;
        }

        public int CountOf(ConsumableDefinition consumable) => _consumables.TryGetValue(consumable, out int count) ? count : 0;

        public void AddConsumable(ConsumableDefinition consumable, int count = 1)
        {
            if (count <= 0) return;
            bool fresh = !_consumables.ContainsKey(consumable);
            _consumables[consumable] = CountOf(consumable) + count;
            if (fresh) Place(consumable, -1);
        }

        public bool TakeConsumable(ConsumableDefinition consumable)
        {
            int count = CountOf(consumable);
            if (count == 0) return false;
            if (count == 1)
            {
                _consumables.Remove(consumable);
                Vacate(consumable);
            }
            else _consumables[consumable] = count - 1;
            return true;
        }

        public int CountOf(MaterialDefinition material) => _materials.TryGetValue(material, out int count) ? count : 0;

        public void AddMaterial(MaterialDefinition material, int count = 1)
        {
            if (count <= 0) return;
            bool fresh = !_materials.ContainsKey(material);
            _materials[material] = CountOf(material) + count;
            if (fresh) Place(material, -1);
        }

        public bool TakeMaterial(MaterialDefinition material, int count = 1)
        {
            int have = CountOf(material);
            if (count < 1 || have < count) return false;
            if (have == count)
            {
                _materials.Remove(material);
                Vacate(material);
            }
            else _materials[material] = have - count;
            return true;
        }

        // How many of the material there are in any quality (MaterialDefinition.Kind).
        public int CountOfKind(MaterialDefinition material) => material.AllQualities.Sum(CountOf);

        // Takes count of the material in any quality, the plainest first. False, and nothing taken, when there are
        // not enough.
        public bool TakeKind(MaterialDefinition material, int count)
        {
            if (count < 1 || CountOfKind(material) < count) return false;
            foreach (var kind in material.AllQualities)
            {
                int take = Math.Min(count, CountOf(kind));
                if (take > 0) TakeMaterial(kind, take);
                count -= take;
                if (count == 0) break;
            }
            return true;
        }

        internal void Clear()
        {
            _items.Clear();
            _runes.Clear();
            _consumables.Clear();
            _materials.Clear();
            _slots.Clear();
            _slots.AddRange(Enumerable.Repeat<object>(null, Slots));
        }

        // Everything carried, in the order an unarranged bag fills its slots.
        IEnumerable<object> Everything() =>
            _items.Cast<object>()
                .Concat(_consumables.Keys)
                .Concat(_runes.Keys)
                .Concat(_materials.Keys);

        bool Holds(object thing) => thing switch
        {
            Item item => _items.Contains(item),
            RuneDefinition rune => _runes.ContainsKey(rune),
            ConsumableDefinition consumable => _consumables.ContainsKey(consumable),
            MaterialDefinition material => _materials.ContainsKey(material),
            _ => false,
        };

        void Place(object thing, int at)
        {
            if (at >= 0 && at < _slots.Count && _slots[at] == null)
            {
                _slots[at] = thing;
                return;
            }
            int empty = _slots.IndexOf(null);
            if (empty >= 0)
            {
                _slots[empty] = thing;
                return;
            }
            // A full grid grows a row.
            _slots.Add(thing);
            while (_slots.Count % RowSlots != 0) _slots.Add(null);
        }

        void Vacate(object thing)
        {
            int slot = SlotOf(thing);
            if (slot < 0) return;
            _slots[slot] = null;
            Trim();
        }

        // Drops empty rows past Slots that a full grid grew.
        void Trim()
        {
            int last = _slots.Count - 1;
            while (last >= 0 && _slots[last] == null) last--;
            int keep = Math.Max(Slots, (last / RowSlots + 1) * RowSlots);
            if (_slots.Count > keep) _slots.RemoveRange(keep, _slots.Count - keep);
        }

        sealed class ReferenceComparer : IEqualityComparer<object>
        {
            public static readonly ReferenceComparer Instance = new ReferenceComparer();
            public new bool Equals(object x, object y) => ReferenceEquals(x, y);
            public int GetHashCode(object obj) => System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(obj);
        }
    }
}
