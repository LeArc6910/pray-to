using System.Linq;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // The smith's enchants (Docs/ElementRework.md 4.4): an element put on a weapon, changed or taken off. The same lines
    // at an anvil (InventoryWindow.Encounters.cs, DrawAnvilWork) and in the smith's own shop, on its [인첸트] tab.
    sealed partial class InventoryWindow
    {
        // The stall keeper who enchants.
        internal const string Smith = "blacksmith";

        internal static bool Enchants(NpcDefinition npc) => npc?.Id == Smith;

        // The weapon the smith's tab works: the one picked, else the one in hand.
        Item WeaponToEnchant()
        {
            var picked = _client.Equipment.Items.Concat(_client.Bag.Items).FirstOrDefault(i => i.Id == _refining);
            if (World.Enchantable(picked)) return picked;
            var held = _client.Equipment[ItemSlot.Weapon];
            return World.Enchantable(held) ? held : null;
        }

        void DrawSmithTab()
        {
            var item = WeaponToEnchant();
            if (item == null)
            {
                GUILayout.Label(Fit("속성을 붙일 무기를 고른다", _textWidth));
                return;
            }
            var essence = _client.Loot?.FindMaterial(World.Essence);
            int have = essence == null ? 0 : _client.Bag.CountOf(essence);
            Card(Sprites.Icon(item), Palette.Of(item.Rarity), ItemText.Name(item), $"{ItemText.SlotName(item.Base.Slot)} Lv{item.Base.Level} · 강화 정수 {have}개",
                $"인첸트: {ItemText.Name(item)} · 강화 정수 {have}개", -1, 0, tooltip: ItemTooltip(item));
            DrawEnchant(item);
        }

        // What the weapon strikes with now, a line for each element with its mark and what it costs, and taking it off.
        void DrawEnchant(Item item)
        {
            if (!World.Enchantable(item)) return;
            GUILayout.Space(4);
            ElementLine(item.Enchant, $"속성 인첸트: {(item.Enchant == SkillTag.None ? "없음" : StatText.TagName(item.Enchant))}");
            HowTo("enchant", ItemText.EnchantHelp, _textWidth);
            var loot = _client.Loot;
            var essence = loot?.FindMaterial(World.Essence);
            int have = essence == null ? 0 : _client.Bag.CountOf(essence);
            var enabled = GUI.enabled;
            foreach (var element in World.ElementOrder)
            {
                string name = StatText.TagName(element);
                GUILayout.BeginHorizontal();
                ElementIcon(element, ButtonHeight);
                var wide = GUILayout.Width(_textWidth - ElementIconWidth - 4);
                if (World.EnchantCost(item, element, loot) is var (cost, material, count))
                {
                    int held = _client.Bag.CountOf(material);
                    GUI.enabled = enabled && have >= cost && held >= count;
                    if (Ui.LayoutButton($"{name} 인첸트 (정수 {cost}, {material.Name} {held}/{count})", wide, GUILayout.Height(ButtonHeight)))
                        Send(_client.EnchantCommand(item.Id, element), Sound.Craft);
                }
                else
                {
                    GUI.enabled = false;
                    Ui.LayoutButton(item.Enchant == element ? $"{name} 인첸트됨" : $"{name} 인첸트", wide, GUILayout.Height(ButtonHeight));
                }
                GUI.enabled = enabled;
                GUILayout.EndHorizontal();
            }
            if (item.Enchant == SkillTag.None) return;
            GUI.enabled = enabled && have >= World.DisenchantEssence;
            if (Ui.LayoutButton($"인첸트 지우기 (정수 {World.DisenchantEssence})", Ui.Look.Danger, GUILayout.Height(ButtonHeight)))
                Send(_client.EnchantCommand(item.Id, SkillTag.None), Sound.Break);
            GUI.enabled = enabled;
        }

        const float ElementIconWidth = 22;

        static void ElementIcon(SkillTag element, float height)
        {
            var rect = GUILayoutUtility.GetRect(ElementIconWidth, height, GUILayout.Width(ElementIconWidth), GUILayout.Height(height));
            if (element != SkillTag.None && Event.current.type == EventType.Repaint) UiSkin.Icon(rect, ElementMarks.Glyph(element), Palette.Of(element));
        }

        // A line in the element's colour behind its mark (none for None).
        void ElementLine(SkillTag element, string text)
        {
            if (element == SkillTag.None)
            {
                GUILayout.Label(Fit(text, _textWidth));
                return;
            }
            GUILayout.BeginHorizontal();
            ElementIcon(element, 20);
            var previous = GUI.color;
            GUI.color = Palette.Of(element);
            float width = _textWidth - ElementIconWidth - 4;
            GUILayout.Label(Fit(text, width), GUILayout.Width(width));
            GUI.color = previous;
            GUILayout.EndHorizontal();
        }

        // The element's mark in the corner of an enchanted weapon's square.
        static void EnchantMark(Rect area, Item item)
        {
            if (item == null || item.Enchant == SkillTag.None || Event.current.type != EventType.Repaint) return;
            var glyph = ElementMarks.Glyph(item.Enchant);
            var size = UiSkin.IconSize(glyph);
            var at = new Rect(area.x + 3, area.y + 3, size.x, size.y);
            UiSkin.Icon(new Rect(at.x + 1, at.y + 1, at.width, at.height), glyph, new Color(0, 0, 0, 0.85f));
            UiSkin.Icon(at, glyph, Palette.Of(item.Enchant));
        }
    }
}
