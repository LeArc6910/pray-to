using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // The side quests on screen (quests.csv, Docs/Story.md 곁이야기, 2026-12-27): a person's quests under the last line of
    // their talk, the talk of the one picked, and the [살펴보기] over a spot one sends to look at. What there is to do is said
    // here for the goal list, the journal and the talk alike.
    sealed partial class StoryScreen
    {
        // As many of a person's quests under their talk at once, and rows with the questions (asks.csv) after them: a phone
        // held sideways has room for no more. With more quests than that, the last of those rows turns to the others.
        const int MostErrands = 4;
        const int MostRows = 7;
        // How long a person waits to go on by themselves after their quest's stage is done (the host's word comes back).
        const float GoOnSeconds = 3;

        static readonly List<QuestNow> NoErrands = new List<QuestNow>();

        // The quests of the person talked with, as found when the talk opened.
        List<QuestNow> _errands = NoErrands;
        // Which of them are listed, when there are too many to list at once.
        int _errandPage;
        // The quest whose words are on the box, and whether they are what a look at a spot found.
        QuestNow? _quest;
        bool _looking;
        // A stage just finished by talking, and until when its person may go on with the next.
        QuestStage _finished;
        float _goOnUntil;

        // Those listed now. The last page is a full one too, so the button that turns them stays where it is.
        IReadOnlyList<QuestNow> Errands => !Listing ? NoErrands
            : !MoreErrands ? _errands
            : _errands.GetRange(Math.Min(_errandPage * ErrandsAPage, _errands.Count - ErrandsAPage), ErrandsAPage);

        const int ErrandsAPage = MostErrands - 1;
        bool MoreErrands => Listing && _errands.Count > MostErrands;
        int ErrandPages => (_errands.Count + ErrandsAPage - 1) / ErrandsAPage;
        string MoreLabel => $"다른 곁이야기 ({_errandPage + 1}/{ErrandPages})";
        // The rows the quests take under the talk.
        int ErrandRows => Errands.Count + (MoreErrands ? 1 : 0);

        void TurnErrands()
        {
            Sounds.Play(Sound.Click);
            _errandPage = (_errandPage + 1) % ErrandPages;
        }

        // Whether the last line has the person's quests and questions under it: not under a question of the story's own, a
        // quest's own words, at a stall or in an ending.
        bool Listing => _choices == null && _quest == null && !_looking && _merchant == null && !_memory && !EndingOpen;

        // A quest's place among the others in the list: one to tell of or to hear on stands out, one under way is faint.
        string ErrandLabel(QuestNow quest) => _client.Reports(quest) ? $"! {quest.Quest.Name}" : quest.Taken ? $"{quest.Quest.Name} (하는 중)" : $"곁이야기: {quest.Quest.Name}";

        // Its button in the list. True when pressed.
        bool ErrandButton(Rect rect, QuestNow quest)
        {
            bool reports = _client.Reports(quest);
            var colour = GUI.color;
            if (quest.Taken && !reports) GUI.color = new Color(colour.r, colour.g, colour.b, colour.a * 0.55f);
            bool pressed = Ui.Button(rect, ErrandLabel(quest), reports ? Ui.Look.Primary : Ui.Look.Normal);
            GUI.color = colour;
            return pressed;
        }

        // The person's words for the quest take the talk's place. What the talk was to tell the host is told first.
        void TalkOfQuest(QuestNow quest)
        {
            Sounds.Play(Sound.Click);
            if (_tellsHost) _send(_client.TalkStoryCommand());
            _tellsHost = false;
            _quest = quest;
            _person = quest.Stage.Who;
            _looking = false;
            _choices = null;
            _hearing = null;
            _skipTo = null;
            _finished = null;
            _line = 0;
            LastRumor = null;
            StartLine();
            var stage = quest.Stage;
            var said = stage.LinesFor(_client.Past).Select(l => (l.Speaker?.Name ?? "", l.Text)).ToList();
            if (said.Count == 0) said.Add(("", Doing(_client, quest)));
            bool brought = stage.Goal == QuestGoal.Have && _client.HeldFor(stage) >= stage.Count;
            var thanks = (stage.Who.Name, stage.Thanks.Length > 0 ? stage.Thanks : stage.Who.Thanks.Length > 0 ? stage.Who.Thanks : "가져왔군. 고맙다.");
            if (stage.Choices.Count > 0)
            {
                _lines = quest.Taken ? said.Skip(said.Count - 1).ToList() : said;
                _choices = stage.Choices.Select(c => new Reply(c.Text, c.OpenTo(_client.Past), c.Reason)).ToList();
            }
            else if (!quest.Taken)
            {
                _lines = said;
                _tellsHost = true;
                if (brought) _lines.Add(thanks);
                else if (stage.Goal != QuestGoal.None) _skipTo = Doing(_client, new QuestNow(stage, true, 0));
            }
            else if (brought)
            {
                _lines = new List<(string, string)> { thanks };
                _tellsHost = true;
            }
            else _lines = new List<(string, string)> { said[said.Count - 1], ("", Doing(_client, quest)) };
        }

        // The end of a quest's talk ([알겠다]): the host is told, and when that finishes the stage, its person may go on.
        void TellQuest(QuestNow quest)
        {
            _send(_client.TalkQuestCommand(quest.Quest));
            var stage = quest.Stage;
            if (stage.Goal == QuestGoal.None || stage.Goal == QuestGoal.Have && _client.HeldFor(stage) >= stage.Count) GoOnAfter(stage);
        }

        void GoOnAfter(QuestStage stage)
        {
            _finished = stage;
            _goOnUntil = Time.unscaledTime + GoOnSeconds;
        }

        // Once the host has moved the quest on, the same person says what comes next, without being asked again.
        void GoOn()
        {
            if (_finished == null) return;
            if (_lines != null || _waypoints || Time.unscaledTime > _goOnUntil)
            {
                _finished = null;
                return;
            }
            foreach (var quest in _client.QuestsFrom(_finished.Who))
            {
                if (quest.Quest != _finished.Quest) continue;
                if (quest.Stage == _finished) return;
                _finished = null;
                if (!quest.Taken) TalkOfQuest(quest);
                return;
            }
            if (!_client.Quests.TryGetValue(_finished.Quest.Id, out var state) || state.Stage != _finished.Id) _finished = null;
        }

        // ---- Looking at a spot ----

        // What follows [살펴보기]: " (G)" on a PC while G would look (GameRoot.Meet).
        public string SpotKeyHint { get; set; } = "";

        void DrawSpotButton(Camera camera)
        {
            if (_client.SpotNear() is var (quest, at) && WorldButton(camera, new Vector3(at.X, at.Y + 1.1f, 0), "살펴보기" + SpotKeyHint)) LookAt(quest);
        }

        // Looks at the spot in reach, as its button would. False when there is none.
        public bool LookNear()
        {
            if (Open || !(_client.SpotNear() is var (quest, _))) return false;
            LookAt(quest);
            return true;
        }

        void LookAt(QuestNow quest)
        {
            Sounds.Play(Sound.Click);
            _send(_client.LookQuestCommand(quest.Quest));
            _lines = quest.Stage.FoundFor(_client.Past).Select(l => (l.Speaker?.Name ?? "", l.Text)).ToList();
            if (_lines.Count == 0) _lines = null;
            _looking = true;
            _quest = null;
            _person = null;
            _choices = null;
            _merchant = null;
            _memory = false;
            _tellsHost = false;
            _skipTo = null;
            _line = 0;
            StartLine();
        }

        // ---- What there is to do ----

        // Whether the player has begun it: heard of, not only on offer.
        public static bool Begun(WorldClient client, QuestNow quest) => quest.Taken || client.Quests.ContainsKey(quest.Quest.Id);

        // What the quest asks now, with how far along it is.
        public static string Doing(WorldClient client, QuestNow quest)
        {
            var stage = quest.Stage;
            string when = stage.Times.Count > 0 ? $" ({stage.TimeText})" : "";
            if (!quest.Taken || stage.Goal == QuestGoal.None) return $"{stage.Who.Name}에게 말 걸기{(stage.Goal == QuestGoal.None ? when : "")}";
            string count = stage.Counts && stage.Count > 1 ? $" {Math.Min(quest.Count, stage.Count)}/{stage.Count}" : "";
            if (stage.Goal == QuestGoal.Have)
                return $"{stage.Material?.Name ?? stage.Consumable?.Name} {Math.Min(client.HeldFor(stage), stage.Count)}/{stage.Count} 모아 {stage.Who.Name}에게 가져가기";
            if (stage.Todo.Length > 0) return stage.Todo + count + when;
            return stage.Goal switch
            {
                QuestGoal.Reach => $"{stage.Place.Name}에 가기",
                QuestGoal.Boss => $"{client.BossName(stage.Boss)} 쓰러뜨리기",
                QuestGoal.Elite => (stage.Biome is Biome biome ? BiomeMap.Name(biome) + "의 " : "") + "정예 무리 쓰러뜨리기" + count,
                QuestGoal.Poi => (stage.PoiKind == "camp" ? "야영지에서 쉬기" : "제단에 기도하기") + count,
                _ => stage.Todo,
            } + when;
        }

        // Where it leads now: its person while they are to be talked to or brought something, the place it names; null when
        // it can be done anywhere.
        public static PlaceSite SiteOf(WorldClient client, QuestNow quest)
        {
            var stage = quest.Stage;
            // Who speaks for one that is gone is where that ending took them (Lu, by the door or in the village).
            if (stage.StandsIn) return client.SiteOf(stage.Who.As(client.StoryChoices).Place);
            if (!quest.Taken || stage.ByTalk) return client.SiteOf(stage.Who.Place);
            return stage.Place != null ? client.SiteOf(stage.Place) : null;
        }

        public static string Hint(QuestNow quest)
        {
            string hint = Settings.Rumors && quest.Stage.Rumor.Length > 0 ? quest.Stage.Rumor : quest.Stage.Hint;
            return quest.Taken && hint.Length > 0 ? hint : null;
        }

        // The goal list's lines for the quests begun, after the story's (`sides` side stories of them already): two of both
        // together, at least one quest, and on a short screen one of either. One followed from the journal always shows, right
        // after the main story's.
        void AddQuests(List<(string Title, string Text)> entries, string tracked, int sides, ref int at)
        {
            int shown = 0;
            foreach (var quest in _client.CurrentQuests.Where(q => Begun(_client, q)).OrderBy(q => _client.Reports(q) ? 0 : 1))
            {
                bool followed = tracked == "quest:" + quest.Quest.Id;
                bool room = Ui.Short ? sides + shown < 1 : shown < 1 || sides + shown < 2;
                if (!followed && !room) continue;
                string text = Doing(_client, quest);
                if (SiteOf(_client, quest) is PlaceSite site) text += " · " + Way(site);
                if (!Ui.Short && Hint(quest) is string hint) text += "\n" + hint;
                var entry = ($"곁이야기: {quest.Quest.Name}", text);
                if (followed)
                {
                    at = Math.Min(entries.Count, 1);
                    entries.Insert(at, entry);
                }
                else
                {
                    shown++;
                    entries.Add(entry);
                }
            }
        }

        // The quests in the list on the box now, as their buttons say (for the playtests).
        public string ErrandsShown => _lines == null || _line < _lines.Count - 1 ? "" : string.Join(" | ", Errands.Select(ErrandLabel).Concat(MoreErrands ? new[] { MoreLabel } : Array.Empty<string>()));

        // The quest whose words are on the box ("" for none), and whether it is what a look found (for the playtests).
        public string QuestShown => _lines == null ? "" : _looking ? "look" : _quest?.Stage.Id ?? "";

        // As a quest's button would, for the PlayMode scene; false when it is not there to press.
        public bool PressErrand(int index)
        {
            if (ErrandsShown.Length == 0 || index < 0 || index >= Errands.Count) return false;
            TalkOfQuest(Errands[index]);
            return true;
        }

        // As [다른 곁이야기] would; false when all of them are listed.
        public bool PressMoreErrands()
        {
            if (ErrandsShown.Length == 0 || !MoreErrands) return false;
            TurnErrands();
            return true;
        }
    }
}
