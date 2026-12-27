using System.Collections.Generic;
using System.Linq;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // The side quests in the journal (quests.csv, Docs/Story.md 곁이야기, 2026-12-27): on the goals page a card for each
    // begun and who has one to give; on the story page each chapter's, with how many of them are done, read again from start
    // to end.
    sealed partial class InventoryWindow
    {
        static readonly Color QuestAccent = new Color(0.25f, 0.45f, 0.62f);

        // The quest being read again, or null.
        QuestDefinition _rereadQuest;

        void DrawQuestGoals()
        {
            foreach (var quest in _client.CurrentQuests)
                if (StoryScreen.Begun(_client, quest)) DrawQuestGoal(quest);
        }

        // Who has one to give, not what: they say it themselves.
        void DrawQuestOffers()
        {
            var offers = _client.CurrentQuests.Where(q => !StoryScreen.Begun(_client, q) && q.Stage.OfferedAt(_client.Clock))
                .Select(q => $"{q.Stage.Who.Name} ({q.Stage.Who.Place.Name})").Distinct().ToList();
            if (offers.Count == 0) return;
            PageHeading("곁이야기가 있는 사람");
            PageLine(string.Join(", ", offers), InkDark);
        }

        void DrawQuestGoal(QuestNow quest)
        {
            var stage = quest.Stage;
            var note = new Note { Tag = "곁이야기", Title = $"{quest.Quest.Chapter}: {quest.Quest.Name}", Accent = QuestAccent };
            Person(note, stage.Who);
            note.Lines.Add(($"할 일: {StoryScreen.Doing(_client, quest)}", InkDark));
            if (StoryScreen.Hint(quest) is string hint) note.Lines.Add((hint, InkFaint));
            var site = StoryScreen.SiteOf(_client, quest);
            if (site != null) note.Lines.Add(($"길: {WayTo(site)}", InkFaint));
            if (quest.Taken && (stage.Counts || stage.Goal == QuestGoal.Have))
            {
                int have = Mathf.Min(stage.Counts ? quest.Count : _client.HeldFor(stage), stage.Count);
                note.Share = (float)have / Mathf.Max(1, stage.Count);
                note.BarText = $"{have}/{stage.Count}";
            }
            if (stage.Rewards.Count > 0) note.Lines.Add(($"보상: {stage.RewardText}", InkGreen));
            if (site != null) note.Buttons.Add(("지도에서 보기", () => ShowPlaceOnMap(site), Ui.Look.Normal));
            AddTrack(note, "quest:" + quest.Quest.Id);
            DrawNote(note);
        }

        void AddTrack(Note note, string key)
        {
            note.Tracked = _screens.Tracked == key;
            note.Buttons.Add((note.Tracked ? "추적 그만" : "추적", () => _screens.Track(key), note.Tracked ? Ui.Look.Primary : Ui.Look.Normal));
        }

        // Each chapter with a quest begun: how many of its quests are done, then those begun, a row each.
        void DrawQuestsTold(StoryData story)
        {
            foreach (var chapter in story.Quests.GroupBy(q => q.Chapter))
            {
                var begun = chapter.Where(q => _client.Quests.ContainsKey(q.Id)).ToList();
                if (begun.Count == 0) continue;
                var r = Room(24);
                Write(new Rect(r.x + 4, r.y + 4, r.width - 8, 18), $"§ {chapter.Key} · 곁이야기 {begun.Count(q => _client.Quests[q.Id].Done)}/{chapter.Count()}", InkGold);
                foreach (var quest in begun) QuestRow(quest);
            }
        }

        // A quest by its name, with its slot and whether it is done: pressed, what was said is read again.
        void QuestRow(QuestDefinition quest)
        {
            bool done = _client.Quests[quest.Id].Done;
            var r = Room(Controls.UsingTouch ? 36 : 22);
            bool over = !Controls.UsingTouch && r.Contains(Event.current.mousePosition);
            if (over && Event.current.type == EventType.Repaint) Fill(r, new Color(1f, 0.97f, 0.86f, 0.5f));
            string slot = QuestSheet.SlotNames[(int)quest.Slot];
            Write(new Rect(r.x + 16, r.y, r.width - 40, r.height), $"· {quest.Name} ({slot}){(done ? "" : " · 하는 중")}", over ? InkRed : done ? InkDark : InkFaint, align: TextAnchor.MiddleLeft);
            Write(new Rect(r.xMax - 24, r.y, 16, r.height), ">", InkRed, align: TextAnchor.MiddleCenter);
            if (Ui.Invisible(r, "다시 읽기: " + quest.Name)) _journalAfter = () => RereadQuest(quest);
        }

        void RereadQuest(QuestDefinition quest)
        {
            _rereadQuest = quest;
            _rereadFrom = _journalScroll[(int)JournalSection.Story].y;
            _journalScroll[(int)JournalSection.Story].y = 0;
        }

        // The stages passed, and the one under way once taken: what was said, the answer given, what a look found and the
        // thanks for what was brought.
        void DrawQuestReread()
        {
            var back = Room(GrowthButton + 4);
            if (Ui.Button(new Rect(back.x, back.y, 100, GrowthButton), "돌아가기")) _journalAfter = EndReread;
            PageHeading($"{_rereadQuest.Chapter} · {_rereadQuest.Name}");
            if (!_client.Quests.TryGetValue(_rereadQuest.Id, out var state)) return;
            var past = _client.Past;
            foreach (var (id, answer) in state.Passed)
            {
                if (!(_rereadQuest.Stage(id) is QuestStage stage)) continue;
                SaidLines(stage.LinesFor(past));
                if (answer > 0 && answer <= stage.Choices.Count) PageLine($"고른 말: \"{stage.Choices[answer - 1].Text}\"", InkRed, 4);
                // What a look found is no one's word: it stands under what was done.
                var found = stage.FoundFor(past);
                if (found.Count > 0) PageLine($"한 일: {stage.Todo}", InkRed, 4);
                SaidLines(found);
                if (stage.Thanks.Length > 0) SaidLines(new[] { (stage.Who, stage.Thanks, (StoryWhen)null) });
                Room(6);
            }
            if (state.Done || !(_client.CurrentQuests.FirstOrDefault(q => q.Quest == _rereadQuest && q.Taken) is { Stage: { } now })) return;
            SaidLines(now.LinesFor(past));
        }
    }
}
