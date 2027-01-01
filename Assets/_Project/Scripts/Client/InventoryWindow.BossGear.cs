using System.Collections.Generic;
using System.Linq;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // [보스 장비] at the workbench (BossForge, Docs/CraftingCombos.md 4.2): the bosses beaten as squares, each by the
    // material it leaves with how many are at hand, and the picked boss's pieces under them; in the other pane the picked
    // piece, what it takes and [만들기]. Picking is a press, never a hover, so a finger reads all that a mouse does.
    sealed partial class InventoryWindow
    {
        const string BossTab = "보스 장비";
        // The boss and the piece picked (BossDefinition.Id, ItemBase.Id): kept while the game runs, one gone for the first there is.
        string _forgeBoss, _forgePiece;

        void DrawBossGear(Rect rest)
        {
            var (list, work) = Split(rest, 0.55f);
            PaneTouch(list, work);
            var beaten = _client.ForgeBosses.Where(b => !_craftableOnly || PiecesOf(b).Count > 0).ToList();
            var boss = beaten.FirstOrDefault(b => b.Id == _forgeBoss) ?? beaten.FirstOrDefault();
            var pieces = boss == null ? new List<BossGear>() : PiecesOf(boss);
            string held = _client.Equipment[ItemSlot.Weapon]?.Base.Kind?.Id;
            var piece = pieces.FirstOrDefault(g => g.Item.Id == _forgePiece) ?? pieces.FirstOrDefault(g => g.Item.Kind != null && g.Item.Kind.Id == held) ?? pieces.FirstOrDefault();
            _thingScroll = Pane(list, _thingScroll, () => ForgeList(beaten, boss, pieces, piece));
            _bagScroll = Pane(work, _bagScroll, () => ForgeWork(piece), "만들 장비");
        }

        List<BossGear> PiecesOf(BossDefinition boss) => _client.Forge.Of(boss.Id).Where(g => !_craftableOnly || _client.CanCraft(g.Recipe)).ToList();

        void ForgeList(List<BossDefinition> beaten, BossDefinition boss, List<BossGear> pieces, BossGear piece)
        {
            int known = _client.ForgeBosses.Count();
            GUILayout.Label(Fit($"쓰러뜨린 보스 {known}/{_client.Forge.Bosses.Count}", _textWidth));
            HowTo("bossgear", "한 번이라도 쓰러뜨린 보스의 장비는 그 보스가 남긴 재료를 모아 골라 만든다. 드랍과 똑같은 전설 장비가 나온다.", _textWidth);
            if (boss == null)
            {
                GUILayout.Label(Fit(known == 0 ? "아직 쓰러뜨린 보스가 없다. 보스를 쓰러뜨리면 그 보스의 장비가 여기에 나온다" : "지금 가진 재료로 여기서 만들 수 있는 것이 없다", _textWidth));
                return;
            }
            GUILayout.Space(4);
            float cell = Controls.UsingTouch ? 46 : 40;
            var grid = Grid(beaten.Count, cell);
            for (int i = 0; i < beaten.Count; i++)
            {
                // A pair leaves two materials: the square shows the one there is less of, which is what holds a piece back.
                var trophy = _client.Forge.TrophiesOf(beaten[i].Id).OrderBy(t => _client.Available(t.Material) / t.Count).First().Material;
                if (!Cell(CellAt(grid, i, cell), Sprites.Icon(trophy), $"보스 {beaten[i].Name}", $"{_client.Available(trophy)}", Palette.Material, beaten[i] == boss,
                    $"{beaten[i].Name}\n{TrophyLine(beaten[i])}")) continue;
                _forgeBoss = beaten[i].Id;
                Sounds.Play(Sound.Click);
            }
            GUILayout.Space(6);
            GUILayout.Label(Fit($"{boss.Name} (레벨 {boss.Level})", _textWidth));
            GUILayout.Label(Fit(TrophyLine(boss), _textWidth));
            ForgeCells("방어구와 장신구", pieces.Where(g => g.Item.Slot != ItemSlot.Weapon).ToList(), piece, cell);
            ForgeCells("무기", pieces.Where(g => g.Item.Slot == ItemSlot.Weapon).ToList(), piece, cell);
        }

        // "광맥 이빨 7개 (한 판에 1개)", a line for each of a pair's two.
        string TrophyLine(BossDefinition boss) =>
            string.Join("\n", _client.Forge.TrophiesOf(boss.Id).Select(t => $"{t.Material.Name} {_client.Available(t.Material)}개 (한 판에 {t.Count}개)"));

        void ForgeCells(string heading, List<BossGear> pieces, BossGear chosen, float cell)
        {
            if (pieces.Count == 0) return;
            GUILayout.Space(4);
            GUILayout.Label(Fit(heading, _textWidth));
            var grid = Grid(pieces.Count, cell);
            for (int i = 0; i < pieces.Count; i++)
            {
                var item = pieces[i].Item;
                if (!Cell(CellAt(grid, i, cell), Sprites.Icon(item), item.Name, null, Palette.Of(Rarity.Legendary), pieces[i] == chosen, GearTooltip(item), dim: !_client.CanCraft(pieces[i].Recipe))) continue;
                _forgeBoss = pieces[i].Boss.Id;
                _forgePiece = item.Id;
                _bagScroll = Vector2.zero;
                Sounds.Play(Sound.Click);
            }
        }

        void ForgeWork(BossGear gear)
        {
            if (gear == null)
            {
                GUILayout.Label(Fit("만들 장비를 고른다", _textWidth));
                return;
            }
            var enabled = GUI.enabled;
            bool can = _client.CanCraft(gear.Recipe);
            string what = gear.Item.Kind?.Name ?? ItemText.SlotName(gear.Item.Slot);
            string sub = $"{what} · 레벨 {gear.Item.Level} · {_client.CraftSeconds(gear.Recipe):0.#}초";
            Card(Sprites.Icon(gear.Item), Palette.Of(Rarity.Legendary), gear.Item.Name, sub, $"{gear.Item.Name} · {sub}", -1, 0, tooltip: GearTooltip(gear.Item), dim: !can, whole: true);
            foreach (var (material, count) in gear.Recipe.Ingredients)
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
            GUI.enabled = enabled && can;
            if (Ui.LayoutButton("만들기", Ui.Look.Primary, GUILayout.Height(ButtonHeight))) Send(_client.CraftCommand(gear), Sound.Click);
            GUI.enabled = enabled;
            GUILayout.Space(4);
            // The name is on the card already.
            GUILayout.Label(Fit(string.Join("\n", GearTooltip(gear.Item).Split('\n').Skip(1).Select(l => l.Trim())), _textWidth));
            GUILayout.Label(Fit($"분해하면 정수와 함께 {TrophyText(_client.Forge.SalvageOf(gear.Item))}", _textWidth));
        }

        static string TrophyText(IEnumerable<(MaterialDefinition Material, int Count)> trophies) => string.Join(", ", trophies.Select(t => $"{t.Material.Name} {t.Count}개"));
    }
}
