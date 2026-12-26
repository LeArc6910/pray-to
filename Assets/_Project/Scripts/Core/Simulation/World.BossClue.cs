using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // Finding out how a boss is woken (Docs/BossEncounters.md 4절, boss_hints.csv): each player asks the people who know,
    // who say more the longer they are stuck, and the waking itself is learned by all who are there. Anyone may wake it
    // with no word of it heard. What each has found out is their own (Player.Clues).
    public sealed partial class World
    {
        // How much time in an arena goes by between two tellings (ten seconds).
        const int ToldEvery = 10 * TicksPerSecond;

        public BossHints HintsOf(BossDefinition boss) => Story?.Hints.FirstOrDefault(h => h.Boss == boss.Id);

        BossClue ClueOf(Player player, string boss)
        {
            if (!player.Clues.TryGetValue(boss, out var clue)) player.Clues[boss] = clue = new BossClue();
            return clue;
        }

        // Whether the player was given the step that asks for the boss (or is past it, or has felled it).
        bool Asks(Player player, BossHints hints) =>
            Story.Heard(hints.Step, player.JourneyStep, player.JourneyTaken, player.SideSteps, player.SideTaken, player.StoryChoices) || HasFelled(player, hints);

        static bool HasFelled(Player player, BossHints hints) => player.Records.TryGetValue((RecordKind.Boss, hints.Boss), out int felled) && felled > 0;

        // The step that asks for a boss was given to them: from here its people can be asked, and the wait counts.
        void GiveClues(Player player)
        {
            foreach (var hints in Story.Hints)
            {
                if (player.Clues.TryGetValue(hints.Boss, out var had) && had.Given || !Asks(player, hints)) continue;
                ClueOf(player, hints.Boss).Given = true;
                player.ClueVersion++;
            }
        }

        // The person says the next of what they know. False with nothing new to say.
        bool HearHint(Player player, CharacterDefinition who)
        {
            if (!(Story.HintFrom(who, player.Clues) is BossHint hint)) return false;
            player.Clues[hint.Boss].Hear(hint);
            player.ClueVersion++;
            return true;
        }

        // Every half second: the time in the arena of a boss still asleep, and the game's clock gone by since it was asked.
        void UpdateClues()
        {
            const int Every = TicksPerSecond / 2;
            if (Story == null || Story.Hints.Count == 0 || Tick % Every != 0) return;
            foreach (var player in _players)
            {
                // The clock jumps ahead when all sleep, and that is waiting too; it never goes back.
                long passed = player.ClueClock < 0 ? 0 : Math.Max(0, Clock - player.ClueClock);
                player.ClueClock = Clock;
                GiveClues(player);
                foreach (var hints in Story.Hints)
                {
                    var boss = _bosses.FirstOrDefault(b => b.Definition.Id == hints.Boss && !b.IsSecond && !b.IsDead);
                    bool there = boss != null && !player.IsDead && boss.State == BossState.Dormant && StepNow(boss) != null && boss.Arena.Holds(player.Position, ArenaMargin);
                    if (!player.Clues.TryGetValue(hints.Boss, out var clue))
                    {
                        if (!there) continue;
                        clue = ClueOf(player, hints.Boss);
                    }
                    if (clue.Open) continue;
                    if (HasFelled(player, hints))
                    {
                        clue.All = true;
                        player.ClueVersion++;
                        continue;
                    }
                    int stage = hints.StageOf(clue);
                    long told = clue.ArenaTicks / ToldEvery + clue.Waited / (Calendar.TicksPerDay / 24);
                    if (there) clue.ArenaTicks += Every;
                    if (clue.Given) clue.Waited += passed;
                    // Told when it means something new, and now and then so the save (the client's) keeps up.
                    if (hints.StageOf(clue) != stage || clue.ArenaTicks / ToldEvery + clue.Waited / (Calendar.TicksPerDay / 24) != told) player.ClueVersion++;
                }
            }
        }

        // The things lit out of turn: it counts for everyone there, whoever's hand it was.
        void CountFumble(Boss boss)
        {
            if (HintsOf(boss.Definition) == null) return;
            foreach (var player in ThereWith(boss))
            {
                var clue = ClueOf(player, boss.Definition.Id);
                clue.Fumbles++;
                player.ClueVersion++;
            }
        }

        // Its steps done: everyone there knows how it is woken from now on (the journal keeps it).
        void LearnWaking(Boss boss)
        {
            if (HintsOf(boss.Definition) == null) return;
            foreach (var player in ThereWith(boss))
            {
                ClueOf(player, boss.Definition.Id).Woken = true;
                player.ClueVersion++;
            }
        }

        IEnumerable<Player> ThereWith(Boss boss) => _players.Where(p => !p.IsDead && boss.Arena.Holds(p.Position, ArenaMargin));

        // Whether the order over a waking step's things is shown to the player: with hints, once they know the way or have
        // been told it plainly, or when they play with everything told (TellAll); without, with the boss's clue.
        bool SeesOrder(Player viewer, Boss boss)
        {
            var hints = HintsOf(boss.Definition);
            if (hints == null || viewer == null) return KnowsClue(viewer, boss);
            viewer.Clues.TryGetValue(hints.Boss, out var clue);
            return clue != null && (clue.Open || hints.ShowsOrder(clue)) || viewer.TellsAll && KnowsClue(viewer, boss);
        }

        // The player's own setting (Settings.Rumors off): the way is told outright with the story step.
        public void TellAll(int playerId, bool all)
        {
            if (FindPlayer(playerId) is Player player) player.TellsAll = all;
        }

        // Puts back what a character save remembered, after the story and the records. A boss with hints and nothing saved
        // of it whose step was already given or passed (a save from before the hints) is known whole.
        public void RestoreClues(Player player, IEnumerable<(string Boss, BossClue Clue)> clues)
        {
            foreach (var (boss, clue) in clues ?? Enumerable.Empty<(string, BossClue)>())
                if (Story == null || Story.Hints.Any(h => h.Boss == boss)) player.Clues[boss] = clue;
            foreach (var hints in Story?.Hints ?? Array.Empty<BossHints>())
            {
                if (player.Clues.ContainsKey(hints.Boss) || !Asks(player, hints)) continue;
                var clue = ClueOf(player, hints.Boss);
                clue.Given = clue.All = true;
            }
            player.ClueVersion++;
        }
    }
}
