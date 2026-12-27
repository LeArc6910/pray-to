using System.Linq;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // Rift defense (Docs/RiftDefense.md, World.RiftDefense.cs): at a portal town's waypoint or a rift gate, [균열] opens
    // the window to pick the level and the stage (the shards it costs, what the chest holds); [들어가기] while a run
    // stands there; inside before the challenge, [준비] and [도전]. Buttons by Ui.Button for a finger or the mouse.
    public sealed partial class GameRoot
    {
        bool _riftWindow;
        int _riftLevel, _riftStage = 1;

        internal bool RiftWindowOpen => _riftWindow;

        // The button over the player at a portal: open the window, or go into the run standing there.
        void DrawRiftButton()
        {
            if (!_client.CanOpenRift && !_client.CanEnterRift)
            {
                _riftWindow = false;
                return;
            }
            if (_riftWindow) return;
            Vector3 screen = _camera.WorldToScreenPoint(new Vector3(_client.Position.X, _client.Position.Y + 1.9f, 0));
            if (screen.z < 0) return;
            string text = _client.CanEnterRift ? "균열 들어가기" : "균열";
            text += MeetHint(Meeting.Rift);
            if (!Ui.WorldButton(Ui.FromScreen(screen), text, Mathf.Min(Ui.Width - 16, 40 + 12 * text.Length))) return;
            UseRift();
        }

        bool UseRift()
        {
            Sounds.Play(Sound.Click);
            if (_client.CanEnterRift)
            {
                SendToHost(_client.EnterRiftCommand());
                return true;
            }
            if (!_client.CanOpenRift) return false;
            _riftWindow = true;
            var open = _client.RiftLevelsOpen.ToList();
            if (!open.Contains(_riftLevel)) _riftLevel = open.Count > 0 ? open.Last() : 0;
            return true;
        }

        // The window: the open levels, the stages, what the stage costs and gives, and [열기].
        void DrawRiftWindow()
        {
            if (!_riftWindow) return;
            float width = Mathf.Min(Ui.Width - 16, 460);
            float height = Mathf.Min(Ui.Height - 16, 380);
            var area = new Rect((Ui.Width - width) / 2, (Ui.Height - height) / 2, width, height);
            Controls.Block(area);
            UiSkin.Panel(area);
            float x = area.x + 12, y = area.y + 10, inner = area.width - 24;
            int shards = _client.RiftShards;
            GUI.Label(new Rect(x, y, inner, 24), $"균열 방어 · 균열 조각 {shards}개");
            y += 28;

            var levels = _client.RiftLevelsOpen.ToList();
            GUI.Label(new Rect(x, y, inner, 20), "레벨");
            y += 22;
            int columns = Mathf.Max(1, Mathf.FloorToInt(inner / 64));
            for (int i = 0; i < World.RiftLevels.Count; i++)
            {
                int level = World.RiftLevels[i].Level;
                var cell = new Rect(x + i % columns * 64, y + i / columns * 30, 60, 26);
                GUI.enabled = levels.Contains(level);
                if (Ui.Button(cell, level.ToString(), $"riftLevel{level}", GUI.skin.button, Ui.Look.Normal, level == _riftLevel)) _riftLevel = level;
                GUI.enabled = true;
            }
            y += (World.RiftLevels.Count + columns - 1) / columns * 30 + 4;

            GUI.Label(new Rect(x, y, inner, 20), "단계");
            y += 22;
            columns = Mathf.Max(1, Mathf.FloorToInt(inner / 42));
            for (int stage = 1; stage <= World.MaxRiftStage; stage++)
            {
                int i = stage - 1;
                var cell = new Rect(x + i % columns * 42, y + i / columns * 30, 38, 26);
                if (Ui.Button(cell, stage.ToString(), $"riftStage{stage}", GUI.skin.button, Ui.Look.Normal, stage == _riftStage)) _riftStage = stage;
            }
            y += (World.MaxRiftStage + columns - 1) / columns * 30 + 4;

            var row = RiftStageSheet.Current.Of(_riftStage);
            int cost = World.RiftCost(_riftStage);
            string about = $"비용 조각 {cost}개 · 몬스터 생명력 ×{row.Health:0.##} · 피해 ×{row.Damage:0.#}\n"
                + $"보상 장비 {row.Gear}개" + (row.Rare > 0 ? $"(희귀 {row.Rare})" : "") + (row.Epic > 0 ? $"(영웅 {row.Epic})" : "") + $" · 룬·수정 {row.Runes}개"
                + (row.OldAffix ? " · 균열 속성 하나" : "");
            float aboutHeight = area.yMax - 44 - y;
            GUI.Label(new Rect(x, y, inner, aboutHeight), Ui.Wrap(about, GUI.skin.label, inner));

            var open = new Rect(area.x + 12, area.yMax - 40, (inner - 8) / 2, 30);
            var close = new Rect(open.xMax + 8, open.y, open.width, 30);
            GUI.enabled = _riftLevel > 0 && shards >= cost;
            if (Ui.Button(open, shards >= cost ? "열기" : "조각이 모자람", "riftOpen"))
            {
                Sounds.Play(Sound.Click);
                SendToHost(_client.OpenRiftCommand(_riftLevel, _riftStage));
                _riftWindow = false;
            }
            GUI.enabled = true;
            if (Ui.Button(close, "닫기", "riftClose"))
            {
                Sounds.Play(Sound.Click);
                _riftWindow = false;
            }
        }

        // Inside before the challenge: [준비]/[준비 취소] and [도전], under [던전 나가기]; on a phone held sideways, where the
        // skill buttons are there, over the time and place lines (Ui.BesideCell).
        void DrawRiftPrepButtons()
        {
            if (!_client.RiftPreparing || _client.IsDead) return;
            bool beside = Ui.InfoBeside;
            var ready = beside ? Ui.BesideCell(0) : Ui.UnderColumn(120, 1);
            var challenge = beside ? Ui.BesideCell(1) : Ui.UnderColumn(120, 2);
            _cornerBeside = beside;
            if (!beside) _cornerBottom = challenge.yMax;
            Controls.Block(ready);
            Controls.Block(challenge);
            bool isReady = _client.Rift.IsReady;
            if (Ui.Button(ready, isReady ? "준비 취소" : "준비", "riftReady"))
            {
                Sounds.Play(Sound.Click);
                SendToHost(_client.RiftReadyCommand(!isReady));
            }
            if (Ui.Button(challenge, "도전", "riftChallenge"))
            {
                Sounds.Play(Sound.Click);
                SendToHost(_client.RiftChallengeCommand());
            }
        }

        // What the bag holds that can go down in a run (World.RiftPlaceableKind): walls, doors, machines.
        System.Collections.Generic.List<MaterialDefinition> RiftPlaceables() =>
            _client.Bag.Materials
                .Where(pair => pair.Value > 0 && pair.Key.Places is TileType kind && World.RiftPlaceableKind(kind))
                .Select(pair => pair.Key)
                .OrderBy(material => material.Name)
                .Take(Ui.Short ? 3 : 5)
                .ToList();

        // Inside a run that is on, with something to put down: the [놓기] column (6절, D2). A finger taps it, the mouse
        // clicks it; the frame on the ground shows where it goes.
        internal bool RiftBuilding => _client.Rift.IsInside && _client.Rift.Open
            && (_client.Rift.Phase == RiftPhase.Prep || _client.Rift.Phase == RiftPhase.Between) && !_client.IsDead && _riftPlaceables > 0;
        int _riftPlaceables;

        // As wide as leaves the middle of the screen, where the button of the door one stands at is, clear: held upright the
        // [놓기] column lay over the door's [던전 나가기] (375×812, 2026-12-27).
        internal static float RiftColumnWidth(float screen) => Mathf.Clamp(screen / 2 - 72, 112, 160);

        void DrawRiftBuildButtons()
        {
            var rift = _client.Rift;
            if (!rift.IsInside || !rift.Open || (rift.Phase != RiftPhase.Prep && rift.Phase != RiftPhase.Between) || _client.IsDead)
            {
                _riftPlaceables = 0;
                return;
            }
            var things = RiftPlaceables();
            _riftPlaceables = things.Count;
            if (things.Count == 0) return;
            bool prep = rift.Phase == RiftPhase.Prep, beside = Ui.InfoBeside;
            // Under [준비] and [도전] with a little air, or in the cells after them.
            int first = prep ? 2 : 0;
            var note = beside ? Ui.BesideCell(first + things.Count) : Ui.UnderColumn(RiftColumnWidth(Ui.Width), prep ? 3 : 1);
            if (prep && !beside) note.y += 8;
            note.height = 20;
            // D8: after the challenge the party has only so many puts (the stage's spares, World.RiftPutsOpen).
            string said = rift.Phase == RiftPhase.Prep ? "도전 뒤에는 거둘 수 없다"
                : rift.PutsLeft > 0 ? $"더 놓기 {rift.PutsLeft}개 · 끝나면 사라진다" : "이 판에 더 놓을 몫을 다 썼다";
            var style = beside ? SmallLine() : GUI.skin.label;
            if (beside) style.alignment = TextAnchor.UpperLeft;
            bool open = World.RiftPutsOpen(rift.Phase, rift.PutsLeft);
            if (beside && !open) note = Ui.BesideCell(first);
            string wrapped = Ui.Wrap(said, style, note.width);
            note.height = Mathf.Max(20, style.CalcHeight(new GUIContent(wrapped), note.width));
            GUI.Label(note, wrapped, style);
            if (beside) _cornerBeside = true;
            else _cornerBottom = note.yMax + 2 + (open ? things.Count * 34 : 0);
            if (!open) return;
            for (int i = 0; i < things.Count; i++)
            {
                var material = things[i];
                var cell = beside ? Ui.BesideCell(first + i) : new Rect(note.x, note.yMax + 2 + i * 34, note.width, 30);
                Controls.Block(cell);
                // A narrow cell (a small phone held sideways) has no room for a long name after "놓기: ".
                string label = $"놓기: {material.Name} {_client.Bag.CountOf(material)}";
                if (GUI.skin.button.CalcSize(new GUIContent(label)).x > cell.width) label = $"{material.Name} {_client.Bag.CountOf(material)}";
                if (Ui.Button(cell, label, $"riftPlace{material.Id}"))
                {
                    Sounds.Play(Sound.Place);
                    SendToHost(_client.PlaceCommand(material));
                }
            }
        }

        // The tracker's line for a run the player is in.
        (string Title, string Text)? RiftTrackerEntry()
        {
            var rift = _client.Rift;
            if (!rift.IsInside || !rift.Open) return null;
            string title = $"균열 방어 Lv {rift.Level} · {rift.Stage}단계";
            string text = rift.Phase switch
            {
                RiftPhase.Prep => $"준비 {rift.Ready}/{rift.Inside} · 벽과 포탑을 놓고 [도전]",
                RiftPhase.Between => $"다음 {rift.Wave + 1}/{World.RiftWaves} 물결까지 {rift.SecondsLeft}초 · 탑 {rift.TowerPercent}%",
                RiftPhase.Wave => $"{rift.Wave}/{World.RiftWaves} 물결 · 남은 적 {rift.MonstersLeft} · {rift.SecondsLeft}초 · 탑 {rift.TowerPercent}%",
                RiftPhase.Won => $"막아냈다! 보상은 가방에 · {rift.SecondsLeft}초 뒤 돌아감",
                _ => $"탑이 무너졌다 · {rift.SecondsLeft}초 뒤 돌아감",
            };
            if (rift.Affix != RiftAffix.None && !Ui.Short) text += $"\n{World.AffixNames(rift.Affix)}";
            return (title, text);
        }

        // A rift's banners (World.RiftDefense.cs events).
        internal static string RiftBanner(SimEvent e, int me)
        {
            if (e.Amount >= World.RiftRewardEvent) return e.Source == me ? $"균열 보상: 장비 {e.Amount - World.RiftRewardEvent}개가 가방에 들어왔다" : null;
            if (e.Amount > World.RiftWaveEvent) return e.Amount - World.RiftWaveEvent >= World.RiftWaves ? "마지막 물결! 수호자가 온다" : $"{e.Amount - World.RiftWaveEvent}번째 물결";
            return e.Amount switch
            {
                World.RiftOpened => "균열이 열렸다",
                World.RiftStarted => "도전! 곧 물결이 온다",
                World.RiftCleared => "균열을 막아냈다!",
                _ => "탑이 무너졌다",
            };
        }
    }
}
