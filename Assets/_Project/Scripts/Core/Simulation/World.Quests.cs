using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // The side quests as they are played (quests.csv, StoryQuests.cs, Docs/Story.md 곁이야기, 2026-12-27). A player asks for
    // one by talking to its person, who may have several, and each of a party is at their own place in each. What is
    // counted (bands of elites, camps, shrines) counts for everyone taken with it who is near.
    public sealed partial class World
    {
        // A Quest event's Amount for a stage taken; else it is the stage done, plus one, with QuestOver when that was the last.
        public const int QuestTaken = -1;
        public const int QuestOver = 0x100;

        // The quest as the player has it now, or null (Quests.NowOf).
        public QuestNow? QuestOf(Player player, QuestDefinition quest) => Quests.NowOf(quest, player.Quests, PastOf(player));
        public List<QuestNow> QuestsOf(Player player) => Quests.Current(Story, player.Quests, PastOf(player));

        // Where the person is, for a player near enough to talk to them (the host's slack in), or null. Not only the
        // nearest person: the talk was opened with this one, and another may have walked up since.
        Vec2? InTalk(Player player, CharacterDefinition who)
        {
            foreach (var site in Places)
            {
                if (Vec2.Distance(player.Position, site.Center) > site.Radius + TalkReach + TalkSlack + 1) continue;
                foreach (var (character, at) in site.PeopleAt(Clock, DayMinutes, player.StoryChoices))
                    if (character.Id == who.Id && Vec2.Distance(player.Position, at) <= TalkReach + TalkSlack) return at;
            }
            return null;
        }

        // The quest's stage that this player can talk to its person about just now, or null.
        QuestNow? InTalk(int playerId, int quest, out Player player, out Vec2 at)
        {
            player = FindPlayer(playerId);
            at = default;
            if (player == null || player.IsDead || Story == null || quest < 0 || quest >= Story.Quests.Count) return null;
            if (!(QuestOf(player, Story.Quests[quest]) is QuestNow now) || !now.Stage.OfferedAt(Clock) || !(InTalk(player, now.Stage.Who) is Vec2 near)) return null;
            at = near;
            return now;
        }

        // The player hears the quest's stage from its person in reach: it is taken, or, with what it asks brought, done.
        // False when nothing changed.
        public bool TalkInQuest(int playerId, int quest)
        {
            if (!(InTalk(playerId, quest, out var player, out var at) is QuestNow now)) return false;
            var stage = now.Stage;
            if (!now.Taken)
            {
                var state = Begin(player, stage);
                state.Taken = true;
                Touch(player, state);
                _events.Add(new SimEvent(SimEventType.Quest, player.Id, target: stage.Quest.Index, amount: QuestTaken, position: at));
            }
            // One that asks waits for the answer (ChooseInQuest).
            if (stage.Choices.Count == 0 && stage.ByTalk && GoalMet(player, stage)) CompleteStage(player, stage, 0);
            else return !now.Taken;
            return true;
        }

        // The player answers what the quest's person asked. False when there is no such question or answer.
        public bool ChooseInQuest(int playerId, int quest, int choice)
        {
            if (!(InTalk(playerId, quest, out var player, out _) is QuestNow now)) return false;
            var choices = now.Stage.Choices;
            if (choice < 0 || choice >= choices.Count || !choices[choice].OpenTo(PastOf(player))) return false;
            CompleteStage(player, now.Stage, choice + 1);
            return true;
        }

        // The player looks at the spot the quest's stage sends them to. False when it is not there, not then or not theirs.
        public bool LookInQuest(int playerId, int quest)
        {
            var player = FindPlayer(playerId);
            if (player == null || player.IsDead || Story == null || quest < 0 || quest >= Story.Quests.Count) return false;
            if (!(QuestOf(player, Story.Quests[quest]) is QuestNow now) || !now.Taken || now.Stage.Goal != QuestGoal.Look || !now.Stage.InTime(Clock)) return false;
            if (!(SiteOf(now.Stage.Place) is PlaceSite site) || Vec2.Distance(player.Position, Quests.SpotOf(Map, site, now.Stage)) > Quests.LookReach + TalkSlack) return false;
            CompleteStage(player, now.Stage, 0);
            return true;
        }

        // Whether the stage's goal is met for the player now. A thing looked at is met only by looking (LookInQuest).
        public bool GoalMet(Player player, QuestStage stage)
        {
            switch (stage.Goal)
            {
                case QuestGoal.None:
                    return true;
                case QuestGoal.Reach:
                    return stage.InTime(Clock) && (SiteOf(stage.Place)?.Contains(player.Position) ?? false);
                case QuestGoal.Boss:
                    return player.Records.TryGetValue((RecordKind.Boss, stage.Boss), out int felled) && felled > 0;
                case QuestGoal.Have:
                    return (stage.Material != null ? player.Inventory.CountOf(stage.Material) : player.Inventory.CountOf(stage.Consumable)) >= stage.Count;
                case QuestGoal.Elite:
                case QuestGoal.Poi:
                    return QuestOf(player, stage.Quest) is QuestNow now && now.Stage == stage && now.Count >= stage.Count;
                case QuestGoal.Do:
                    return stage.Condition != null && GuideProgress.IsMet(stage.Condition, GuideFacts.Of(this, player));
            }
            return false;
        }

        // The player's state in the stage's quest, moved to that stage if it was not there (a first talk, or a stage the
        // sheet lost).
        static QuestState Begin(Player player, QuestStage stage)
        {
            if (!player.Quests.TryGetValue(stage.Quest.Id, out var state)) player.Quests[stage.Quest.Id] = state = new QuestState();
            if (state.Stage == stage.Id) return state;
            state.Stage = stage.Id;
            state.Taken = false;
            state.Count = 0;
            return state;
        }

        static void Touch(Player player, QuestState state) => state.Version = ++player.QuestVersion;

        void CompleteStage(Player player, QuestStage stage, int answer)
        {
            if (stage.Goal == QuestGoal.Have)
            {
                if (stage.Material != null) player.Inventory.TakeMaterial(stage.Material, stage.Count);
                else for (int i = 0; i < stage.Count; i++) player.Inventory.TakeConsumable(stage.Consumable);
            }
            GiveRewards(player, stage.Rewards);
            var state = Begin(player, stage);
            state.Passed.Add((stage.Id, answer));
            var next = stage.Quest.Stage(answer > 0 ? stage.Choices[answer - 1].Next : stage.Next);
            state.Stage = next?.Id ?? "";
            state.Done = next == null;
            // The next with nothing to say is theirs at once (QuestStage.Silent).
            state.Taken = next != null && next.Silent;
            state.Count = 0;
            Touch(player, state);
            _events.Add(new SimEvent(SimEventType.Quest, player.Id, target: stage.Quest.Index, amount: stage.Index + 1 + (next == null ? QuestOver : 0), position: player.Position));
        }

        void GiveRewards(Player player, IReadOnlyList<GoalReward> rewards)
        {
            foreach (var reward in rewards)
            {
                if (reward.IsExperience) GainExperience(player, reward.Count);
                else if (reward.Material != null) player.Inventory.AddMaterial(reward.Material, reward.Count);
                else player.Inventory.AddConsumable(reward.Consumable, reward.Count);
            }
            player.InventoryVersion++;
        }

        // The stages the player has taken, in quest order.
        List<QuestNow> TakenBy(Player player)
        {
            var taken = new List<QuestNow>();
            if (player.Quests.Count == 0 || Story == null) return taken;
            var past = PastOf(player);
            foreach (string id in player.Quests.Keys)
                if (Quests.NowOf(Story.Quest(id), player.Quests, past) is QuestNow now && now.Taken) taken.Add(now);
            return taken;
        }

        // Every half second, with the story (UpdateStory): a taken stage whose goal is met by itself is done.
        void UpdateQuests(Player player)
        {
            foreach (var now in TakenBy(player))
                if (!now.Stage.ByTalk && now.Stage.Goal != QuestGoal.Look && GoalMet(player, now.Stage)) CompleteStage(player, now.Stage, 0);
        }

        // Something counted happened to the player: a camp rested at, a shrine prayed at, a band of elites felled near.
        void CountForQuests(Player player, Func<QuestStage, bool> counts)
        {
            foreach (var now in TakenBy(player))
            {
                if (!now.Stage.Counts || now.Count >= now.Stage.Count || !now.Stage.InTime(Clock) || !counts(now.Stage)) continue;
                var state = Begin(player, now.Stage);
                state.Count++;
                Touch(player, state);
            }
        }

        void CountPoi(Player player, string kind) => CountForQuests(player, stage => stage.Goal == QuestGoal.Poi && stage.PoiKind == kind);

        // A band's elites all fell, the last of them there: it counts for every player near enough to share in it.
        void CountElites(Vec2 at)
        {
            if (Story == null || Story.Quests.Count == 0) return;
            var biome = Biomes.At(at);
            foreach (var player in _players)
                if (!player.IsDead && Vec2.Distance(player.Position, at) <= Leveling.ShareRange)
                    CountForQuests(player, stage => stage.Goal == QuestGoal.Elite && (stage.Biome == null || stage.Biome == biome));
        }

        // Puts back what a character save remembered. A quest the sheet does not have (another build's) is kept as it is,
        // to go into the next save; a stage it lost is seen to by QuestDefinition.At.
        public void RestoreQuests(Player player, IEnumerable<(string Quest, QuestState State)> quests)
        {
            foreach (var (id, state) in quests ?? Enumerable.Empty<(string, QuestState)>())
            {
                player.Quests[id] = state;
                Touch(player, state);
            }
        }
    }
}
