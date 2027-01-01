using System.Collections.Generic;
using System.Linq;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // A set comes with a weapon of every kind (Docs/WeaponTable.md): fourteen recipes (the hidden boomerang aside) that
    // would drown the crafting list. The list shows one row for the set's weapon, of the kind in hand, and [종류] opens
    // the kinds under it to choose from, by mouse and by finger alike.
    sealed partial class InventoryWindow
    {
        // The kind chosen for each set's weapon (GearSet.Id → WeaponKind.Id), and the set whose kinds are open.
        readonly Dictionary<string, string> _setKind = new Dictionary<string, string>();
        string _setKindOpen;
        bool _kindsJustOpened;

        // The recipes with each set's weapons gathered in the place of the first: the one chosen, and all its kinds
        // (null for a recipe that is not a set's weapon).
        List<(Recipe Recipe, List<Recipe> Kinds)> OnePerSet(IEnumerable<Recipe> recipes)
        {
            var rows = new List<(Recipe, List<Recipe>)>();
            var all = recipes.ToList();
            var held = _client.Equipment[ItemSlot.Weapon]?.Base.Kind?.Id;
            var seen = new HashSet<GearSet>();
            foreach (var recipe in all)
            {
                var set = SetOf(recipe);
                if (set == null)
                {
                    rows.Add((recipe, null));
                    continue;
                }
                if (!seen.Add(set)) continue;
                var kinds = all.Where(r => SetOf(r) == set).ToList();
                string wanted = _setKind.TryGetValue(set.Id, out var picked) ? picked : held;
                rows.Add((kinds.FirstOrDefault(r => r.Item.Kind?.Id == wanted) ?? kinds[0], kinds.Count > 1 ? kinds : null));
            }
            return rows;
        }

        static GearSet SetOf(Recipe recipe) => recipe.Item != null && recipe.Item.Slot == ItemSlot.Weapon ? recipe.Item.Set : null;

        void ToggleKinds(Recipe recipe)
        {
            string id = SetOf(recipe).Id;
            _setKindOpen = _setKindOpen == id ? null : id;
            _kindsJustOpened = _setKindOpen != null;
            Sounds.Play(Sound.Click);
        }

        // The kinds under the row of a set whose [종류] is open: a square each, the chosen one bright and the ones whose
        // materials are not at hand faint. Picking one changes the row over them and leaves the kinds open to compare.
        void KindCells(Recipe chosen, List<Recipe> kinds)
        {
            if (kinds == null || _setKindOpen != SetOf(chosen).Id) return;
            float cell = Controls.UsingTouch ? 46 : 40;
            GUILayout.Label(Fit($"종류: {ItemText.KindLine(chosen.Item)}", _textWidth), GUILayout.Width(_textWidth));
            var grid = Grid(kinds.Count, cell);
            // Opened at the foot of the list, they would be out of sight: the list goes down to show them all.
            if (_kindsJustOpened && Event.current.type == EventType.Repaint)
            {
                _showDownTo = grid.yMax;
                _kindsJustOpened = false;
            }
            for (int i = 0; i < kinds.Count; i++)
            {
                var recipe = kinds[i];
                if (!Cell(CellAt(grid, i, cell), Sprites.Icon(recipe.Item), $"종류 {recipe.Item.Kind.Name}", null, Palette.Of(Rarity.Common), recipe == chosen,
                    RecipeTooltip(recipe), dim: _client.CraftableTimes(recipe) == 0)) continue;
                _setKind[SetOf(recipe).Id] = recipe.Item.Kind.Id;
                Sounds.Play(Sound.Click);
            }
            GUILayout.Space(6);
        }

        // What a piece of gear would be, before it is made: its name and level, its kind, what it gives, and its set's effects.
        static string GearTooltip(ItemBase item)
        {
            var lines = new List<string> { item.Name, $"  착용 레벨 {item.RequiredLevel}" };
            if (item.Kind != null) lines.Add("  " + ItemText.KindLine(item));
            lines.AddRange(item.Implicits.Select(m => "  " + StatText.Describe(m)));
            lines.AddRange(item.Effects.Select(e => $"  ◆ {e.Describe()}"));
            if (item.Set is GearSet set)
            {
                lines.Add($"  세트: {set.Name}");
                foreach (var bonus in set.AllBonuses)
                {
                    var parts = bonus.Modifiers.Select(StatText.Describe).Concat(bonus.Effects.Select(e => e.Describe())).ToList();
                    if (bonus.ClassBonus.Count > 0) parts.Add(ItemText.ClassLine(bonus.ClassId, bonus.ClassBonus, null));
                    lines.Add($"  · {bonus.Pieces}개: {string.Join(", ", parts)}");
                }
            }
            return string.Join("\n", lines);
        }
    }
}
