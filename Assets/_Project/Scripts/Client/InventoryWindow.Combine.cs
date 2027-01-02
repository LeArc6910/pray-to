using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // [조합] at the workbench (Combining, Docs/CraftingCombos.md 8절): the piece (one's own, or one made from a recipe in
    // the same go), the core that goes into it, and what comes of it. Three panes side by side, or in a narrow window the
    // two picks over the one list they open, and the result under it. Only presses: no dragging and nothing by hover alone.
    sealed partial class InventoryWindow
    {
        const string CombineTab = "조합";
        Vector2 _coreScroll;
        // The piece picked: one's own by its id, else a recipe's by its base; the level of the recipes shown; the core.
        int _combineItem;
        string _combineFrame, _combineCore;
        int _combineLevel;
        // The least room for the tab of a level, with the gap after it.
        const float LevelTabWidth = 32;
        // In a narrow window, whether the list is of the cores.
        bool _combineCores;
        // [조합하기] pressed once on a piece whose core would be lost: what it was pressed for.
        (int Item, string Core) _combineAsked;

        // Whether the list shows what may be worked on only.
        bool Affords(List<(MaterialDefinition Material, int Count)> cost) => cost.Count > 0 && cost.All(c => _client.Available(c.Material) >= c.Count);

        void DrawCombine(Rect rest)
        {
            var loot = _client.Loot;
            var own = _client.Equipment.Items.Concat(_client.Bag.Items).Where(i => GearCore.Fits(i.Base)).ToList();
            var frames = Combining.Frames(loot);
            var levels = frames.Select(r => r.Item.Level).Distinct().OrderBy(l => l).ToList();
            if (!levels.Contains(_combineLevel)) _combineLevel = levels.LastOrDefault(l => l <= _client.Level);
            if (!levels.Contains(_combineLevel)) _combineLevel = levels.FirstOrDefault();
            var item = own.FirstOrDefault(i => i.Id == _combineItem);
            var frame = item != null ? null : frames.FirstOrDefault(r => r.Item.Id == _combineFrame);
            // At first the weapon in hand.
            if (item == null && frame == null) item = own.FirstOrDefault();
            if (item == null && frame == null) frame = frames.FirstOrDefault(r => r.Item.Level == _combineLevel);
            var core = loot.Cores.FirstOrDefault(c => c.Id == _combineCore) ?? loot.Cores.FirstOrDefault(c => Held(c) > 0) ?? loot.Cores.FirstOrDefault();
            if (core == null || item == null && frame == null) return;
            var slot = item?.Base ?? frame.Item;

            Rect pieces, cores, result;
            if (rest.width >= 640)
            {
                float first = Mathf.Round((rest.width - 2 * PaneGap) * 0.33f), second = Mathf.Round((rest.width - 2 * PaneGap) * 0.29f);
                pieces = new Rect(rest.x, rest.y, first, rest.height);
                cores = new Rect(pieces.xMax + PaneGap, rest.y, second, rest.height);
                result = Rect.MinMaxRect(cores.xMax + PaneGap, rest.y, rest.xMax, rest.yMax);
            }
            else
            {
                float pick = TabRowHeight + 4, half = Mathf.Round((rest.width - 4) / 2);
                if (Pick(new Rect(rest.x, rest.y, half, pick), "고른 장비", item != null ? Sprites.Icon(item) : Sprites.Icon(frame.Item), item != null ? ItemText.Name(item) : frame.Item.Name, !_combineCores)) _combineCores = false;
                if (Pick(Rect.MinMaxRect(rest.x + half + 4, rest.y, rest.xMax, rest.y + pick), "고른 핵심", Sprites.Icon(loot.FindMaterial(core.Id)), core.Name, _combineCores)) _combineCores = true;
                var under = Rect.MinMaxRect(rest.x, rest.y + pick + 4, rest.xMax, rest.yMax);
                float top = Mathf.Round((under.height - PaneGap) * 0.42f);
                var list = new Rect(under.x, under.y, under.width, top);
                pieces = _combineCores ? default : list;
                cores = _combineCores ? list : default;
                result = Rect.MinMaxRect(under.x, list.yMax + PaneGap, under.xMax, under.yMax);
            }
            // [조합하기] stays at the foot of the result, out of what scrolls: where a thumb is.
            var foot = new Rect(result.x, result.yMax - ButtonHeight, result.width, ButtonHeight);
            result.yMax = foot.y - 4;
            PaneTouch(pieces, result, cores);
            if (pieces.width > 0) _thingScroll = Pane(pieces, _thingScroll, () => CombinePieces(own, frames, levels, item, frame, core));
            if (cores.width > 0) _coreScroll = Pane(cores, _coreScroll, () => CombineCores(core, slot));
            var cost = item != null ? Combining.CostOf(item, core, loot) : Combining.CostOf(frame, core, loot);
            _bagScroll = Pane(result, _bagScroll, () => CombineResult(item, frame, core, cost), "결과");
            CombineFoot(foot, item, frame, core, cost);
        }

        int Held(GearCore core) => _client.Loot.FindMaterial(core.Id) is MaterialDefinition material ? _client.Available(material) : 0;

        // One of the two picks over the list of a narrow window: its picture and its name, lit while its list is open.
        static bool Pick(Rect area, string probe, Sprite icon, string name, bool open)
        {
            Ui.Probe(probe, area);
            var e = Event.current;
            bool pressed = e.type == EventType.MouseDown && area.Contains(e.mousePosition);
            if (pressed)
            {
                UiMotion.Confirm();
                Sounds.Play(Sound.Click);
                e.Use();
            }
            if (e.type != EventType.Repaint) return pressed;
            UiSkin.Tab(area, GUIContent.none, null, open, area.Contains(e.mousePosition));
            CardStyles();
            float size = area.height - 12;
            Sprites.DrawInGui(new Rect(area.x + 8, area.y + 6, size, size), icon);
            _cardName.normal.textColor = open ? UiSkin.Gold : new Color(0.97f, 0.93f, 0.85f);
            GUI.Label(Rect.MinMaxRect(area.x + 12 + size, area.y, area.xMax - 6, area.yMax), Ui.Wrap(name, _cardName, 9999), _cardName);
            return pressed;
        }

        void CombinePieces(List<Item> own, List<Recipe> frames, List<int> levels, Item picked, Recipe pickedFrame, GearCore core)
        {
            HowTo("combine", "장비 하나에 보스나 정예가 남긴 핵심 재료 하나를 넣는다. 무기, 방어구, 장신구에 넣을 때마다 효과가 다르다. 사냥 세트에는 넣지 못한다.", _textWidth);
            float cell = Controls.UsingTouch ? 46 : 40;
            var mine = own.Where(i => !_craftableOnly || Combining.Takes(i, core) && Affords(Combining.CostOf(i, core, _client.Loot))).ToList();
            GUILayout.Label(Fit(mine.Count > 0 ? "가진 장비에 넣기" : "핵심을 넣을 가진 장비가 없다", _textWidth));
            if (mine.Count > 0)
            {
                var grid = Grid(mine.Count, cell);
                for (int i = 0; i < mine.Count; i++)
                {
                    var item = mine[i];
                    string worn = _client.Equipment.Items.Contains(item) ? "착용" : null;
                    if (!Cell(CellAt(grid, i, cell), Sprites.Icon(item), $"조합 {ItemText.Name(item)}", worn, Palette.Of(item.Rarity), item == picked, ItemTooltip(item), item: item)) continue;
                    (_combineItem, _combineFrame) = (item.Id, null);
                    _bagScroll = Vector2.zero;
                    Sounds.Play(Sound.Click);
                }
            }
            GUILayout.Space(6);
            GUILayout.Label(Fit("새로 만들며 넣기: 장비 레벨", _textWidth));
            // In rows of as many as keep both figures whole.
            int across = Mathf.Clamp(Mathf.FloorToInt((_textWidth + 4) / LevelTabWidth), 1, levels.Count);
            across = Mathf.CeilToInt(levels.Count / Mathf.Ceil(levels.Count / (float)across));
            for (int from = 0; from < levels.Count; from += across)
            {
                var some = levels.GetRange(from, Mathf.Min(across, levels.Count - from));
                var row = GUILayoutUtility.GetRect(_textWidth, TabRowHeight, GUILayout.Width(_textWidth));
                // A last row of fewer keeps the width of the others.
                row.width = (row.width + 4) * some.Count / across - 4;
                int at = RowTabs(row, some.Select(l => l.ToString()).ToArray(), some.IndexOf(_combineLevel));
                if (at >= 0) _combineLevel = some[at];
                GUILayout.Space(4);
            }
            var made = frames.Where(r => r.Item.Level == _combineLevel && (!_craftableOnly || Affords(Combining.CostOf(r, core, _client.Loot)))).OrderBy(r => r.Item.Slot == ItemSlot.Weapon).ToList();
            if (made.Count == 0)
            {
                GUILayout.Label(Fit("지금 가진 재료로 만들 수 있는 것이 없다", _textWidth));
                return;
            }
            var cells = Grid(made.Count, cell);
            for (int i = 0; i < made.Count; i++)
            {
                var piece = made[i].Item;
                if (!Cell(CellAt(cells, i, cell), Sprites.Icon(piece), $"조합 틀 {piece.Name}", null, Palette.Of(Combining.Made), made[i] == pickedFrame, GearTooltip(piece),
                    dim: !Affords(Combining.CostOf(made[i], core, _client.Loot)))) continue;
                (_combineItem, _combineFrame) = (0, piece.Id);
                _bagScroll = Vector2.zero;
                Sounds.Play(Sound.Click);
            }
        }

        void CombineCores(GearCore picked, ItemBase piece)
        {
            CoreCells("보스의 핵심", _client.Loot.Cores.Where(c => c.FromBoss), picked, piece);
            CoreCells("정예의 핵심", _client.Loot.Cores.Where(c => !c.FromBoss), picked, piece);
            GUILayout.Space(4);
            GUILayout.BeginHorizontal();
            var mark = GUILayoutUtility.GetRect(18, 20, GUILayout.Width(18));
            if (Event.current.type == EventType.Repaint) GuardMark(new Vector2(mark.x + 2, mark.y + 4));
            GUILayout.Label(Fit("보호 핵심: 온몸에서 하나만 켜진다", _textWidth - 22), GUILayout.Width(_textWidth - 22));
            GUILayout.EndHorizontal();
        }

        void CoreCells(string heading, IEnumerable<GearCore> all, GearCore picked, ItemBase piece)
        {
            var cores = all.Where(c => !_craftableOnly || Held(c) > 0).OrderBy(c => c.Level).ToList();
            GUILayout.Label(Fit(cores.Count > 0 ? heading : heading + ": 가진 것이 없다", _textWidth));
            if (cores.Count == 0) return;
            float cell = Controls.UsingTouch ? 46 : 40;
            var grid = Grid(cores.Count, cell);
            for (int i = 0; i < cores.Count; i++)
            {
                var core = cores[i];
                int held = Held(core);
                var area = CellAt(grid, i, cell);
                // One not had is faint, and a press on it still shows what it does and where it comes from.
                bool pressed = Cell(area, Sprites.Icon(_client.Loot.FindMaterial(core.Id)), $"핵심 {core.Name}", $"{held}", CoreArt.ColorOf(core), core == picked,
                    string.Join("\n", new[] { core.Name }.Concat(CoreLines(core))), dim: held == 0);
                if (core.GuardsIn(piece.Category) && Event.current.type == EventType.Repaint) GuardMark(new Vector2(area.x + 3, area.y + 3));
                if (!pressed) continue;
                _combineCore = core.Id;
                _bagScroll = Vector2.zero;
                Sounds.Play(Sound.Click);
            }
            GUILayout.Space(6);
        }

        void CombineResult(Item item, Recipe frame, GearCore core, List<(MaterialDefinition Material, int Count)> cost)
        {
            var loot = _client.Loot;
            var piece = item?.Base ?? frame.Item;
            bool same = item != null && item.Core == core;
            var result = item != null ? Combining.With(item, core, loot) : Combining.Sample(frame, core);
            string what = $"{piece.Kind?.Name ?? ItemText.SlotName(piece.Slot)} · 레벨 {result.Level}";
            Card(item != null ? Sprites.Icon(item) : Sprites.Icon(piece), Palette.Of(result.Rarity), ItemText.Name(result), what, $"결과 {ItemText.Name(result)}", -1, 0, tooltip: ItemTooltip(result), whole: true);
            Coloured(CoreArt.ColorOf(core), string.Join("\n", core.EffectsFor(piece.Category).Select(e => $"◆ {e.Describe()}")));
            string off = OffNote(item, core, piece);
            if (off != null) Coloured(new Color(1f, 0.82f, 0.45f), off);
            if (item?.Core != null && !same) Coloured(Worse, $"지금 든 {item.Core.Name}{(StoryScreen.Final(item.Core.Name) ? "은" : "는")} 사라진다");
            GUILayout.Space(2);
            if (same) GUILayout.Label(Fit("이미 이 핵심이 들어 있다", _textWidth));
            else CostLines(cost);

            // The core itself not had: where it comes from, and the sure way to it.
            var trade = Combining.TradeFor(core, _client.Forge, loot);
            GUILayout.Space(6);
            GUILayout.Label(Fit($"{core.Name}: {WhereFrom(core)}", _textWidth));
            if (trade.Count > 0)
            {
                GUILayout.Label(Fit("핵심이 안 나와도 이것을 모으면 하나와 바꾼다", _textWidth));
                CostLines(trade);
                var enabled = GUI.enabled;
                GUI.enabled = enabled && Affords(trade);
                if (Ui.LayoutButton("핵심과 바꾸기", Ui.Look.Normal, GUILayout.Height(ButtonHeight))) Send(_client.TradeCoreCommand(core), Sound.Craft);
                GUI.enabled = enabled;
            }

            GUILayout.Space(6);
            if (item == null)
            {
                GUILayout.Label(Fit("희귀 등급으로 나오고 새 접사가 붙는다. 기본 수치는 그냥 만든 것보다 15% 높다.", _textWidth));
                var worn = _client.Equipment[piece.Slot];
                if (worn != null)
                {
                    GUILayout.Label(Fit($"지금 낀 {ItemText.Name(worn)}보다 (새로 붙을 접사는 빼고):", _textWidth));
                    var differs = Compare(result, worn);
                    foreach (var (text, up) in differs) Coloured(up ? Better : Worse, "  " + text);
                    if (differs.Count == 0) GUILayout.Label(Fit("  수치가 같다", _textWidth));
                }
            }
            GUILayout.Label(Fit("다른 곳에 넣으면", _textWidth));
            foreach (string line in CoreLines(core, piece.Category)) GUILayout.Label(Fit(line, _textWidth));
        }

        void CombineFoot(Rect foot, Item item, Recipe frame, GearCore core, List<(MaterialDefinition Material, int Count)> cost)
        {
            var enabled = GUI.enabled;
            bool can = Affords(cost) && (item != null ? Combining.Takes(item, core) : !_client.Bag.IsFull && _client.MissingStation(frame) == null);
            // A core to be lost is asked about once.
            if (can && item?.Core != null && _combineAsked == (item.Id, core.Id))
            {
                float half = Mathf.Round((foot.width - 4) / 2);
                if (Ui.Button(new Rect(foot.x, foot.y, half, foot.height), "옛 핵심 버리고 넣기", Ui.Look.Danger)) DoCombine(item, frame, core);
                if (Ui.Button(Rect.MinMaxRect(foot.x + half + 4, foot.y, foot.xMax, foot.yMax), "그만두기"))
                {
                    _combineAsked = default;
                    Sounds.Play(Sound.Click);
                }
                return;
            }
            string why = can || item != null ? null : _client.MissingStation(frame) is TileType station ? $"{StationName(station)} 필요" : _client.Bag.IsFull ? "가방이 꽉 찼다" : null;
            GUI.enabled = enabled && can;
            if (Ui.Button(foot, why ?? "조합하기", "조합하기", Ui.Look.Primary))
            {
                if (item?.Core != null)
                {
                    _combineAsked = (item.Id, core.Id);
                    Sounds.Play(Sound.Click);
                }
                else DoCombine(item, frame, core);
            }
            GUI.enabled = enabled;
        }

        void DoCombine(Item item, Recipe frame, GearCore core)
        {
            _combineAsked = default;
            Send(item != null ? _client.PutCoreCommand(item, core) : _client.CombineCommand(frame, core), Sound.Craft);
        }

        // "철 주괴 3/5", green when there is enough.
        void CostLines(List<(MaterialDefinition Material, int Count)> cost)
        {
            foreach (var (material, count) in cost)
            {
                int have = _client.Available(material);
                GUILayout.BeginHorizontal();
                Icon(Sprites.Icon(material));
                var previous = GUI.color;
                if (have >= count) GUI.color = new Color(0.55f, 0.9f, 0.5f, previous.a);
                GUILayout.Label(Fit($"{material.Name} {have}/{count}", _textWidth - IconRoom), GUILayout.Width(_textWidth - IconRoom));
                GUI.color = previous;
                GUILayout.EndHorizontal();
            }
        }

        void Coloured(Color color, string text)
        {
            var previous = GUI.color;
            GUI.color = new Color(color.r, color.g, color.b, previous.a);
            GUILayout.Label(Fit(text, _textWidth));
            GUI.color = previous;
        }

        // Another worn piece whose core would stand in the way of this one's, or null. Of two the higher piece's works.
        string OffNote(Item item, GearCore core, ItemBase piece)
        {
            foreach (var worn in GearCores.Of(_client.Equipment, _client.Equipment[ItemSlot.Weapon]))
            {
                if (worn.State != CoreState.On || worn.Item == item) continue;
                bool weapon = worn.Category == SlotCategory.Weapon;
                if (worn.Category == piece.Category && !weapon)
                    return $"{(piece.Category == SlotCategory.Armor ? "방어구" : "장신구")} 핵심은 하나만 켜진다. 지금은 {ItemText.Name(worn.Item)}의 것이 켜져 있고, 둘 중 레벨이 높은 장비의 것이 켜진다";
                if (worn.Core.GuardsIn(worn.Category) && core.GuardsIn(piece.Category) && worn.Category != piece.Category)
                    return $"보호 핵심은 하나만 켜진다. 지금은 {ItemText.Name(worn.Item)}의 것이 켜져 있고, 둘 중 레벨이 높은 장비의 것이 켜진다";
            }
            return null;
        }

        string WhereFrom(GearCore core)
        {
            if (!core.FromBoss) return $"'{World.AffixName(core.Elite)}' 정예가 가끔 남긴다";
            string boss = _client.Forge.Bosses.FirstOrDefault(b => b.Id == core.From)?.Name ?? core.Name;
            return $"{boss}에게서 나온다. 처음 쓰러뜨리면 반드시 하나";
        }

        static IEnumerable<string> CoreLines(GearCore core, SlotCategory? but = null)
        {
            foreach (var (category, name) in new[] { (SlotCategory.Weapon, "무기"), (SlotCategory.Armor, "방어구"), (SlotCategory.Jewelry, "장신구") })
                if (category != but)
                    yield return $"{name}: {string.Join(", ", core.EffectsFor(category).Select(e => e.Describe()))}";
        }

        static void GuardMark(Vector2 at)
        {
            var size = UiSkin.IconSize(UiIcons.Shield);
            UiSkin.Icon(new Rect(at.x, at.y, size.x, size.y), UiIcons.Shield, new Color(0.62f, 0.82f, 1f));
        }

        // The mark of a core in the other corner of a piece's square, in the core's light.
        static void CoreMark(Rect area, Item item)
        {
            if (item?.Core == null || Event.current.type != EventType.Repaint) return;
            var size = UiSkin.IconSize(UiIcons.Core);
            var at = new Rect(area.xMax - 3 - size.x, area.y + 3, size.x, size.y);
            UiSkin.Icon(new Rect(at.x + 1, at.y + 1, at.width, at.height), UiIcons.Core, new Color(0, 0, 0, 0.85f));
            UiSkin.Icon(at, UiIcons.Core, CoreArt.ColorOf(item.Core));
        }
    }
}
