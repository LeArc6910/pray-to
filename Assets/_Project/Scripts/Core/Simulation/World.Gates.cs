using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // Boss gates (Docs/LevelCurve.md XP2, the owner's choice 2026-11-30): the main story's bosses and the endgame's, in
    // order, each with the level it asks for (Docs/LevelCap60.md 2절). A character cannot grow past the next gate's level
    // plus GateMargin until it passes that gate: by felling its boss, or by finishing the main story step that asks for
    // it. What it earns at the cap is sealed, up to one level's worth (the rest is lost), and comes in at once when the
    // gate is passed. Side bosses (the antlion, the serpent, Grum, Shigure) are no gates. A gate whose boss the world's
    // sheet does not have (an endgame boss not made yet) is passed over.
    public static class LevelGates
    {
        public const int GateMargin = 3;

        public static readonly IReadOnlyList<(string Boss, int Level)> All = new (string, int)[]
        {
            ("cave_warden", 3), ("crystal_queen", 12), ("mad_general", 15), ("crown_wraith", 22), ("lava_titan", 23),
            ("void_lord", 32), ("black_knight", 40), ("silk_mother", 43),
            ("plague_marshal", 45), ("royal_colossus", 48), ("gate_twins", 51), ("hero_kyle", 54), ("old_demon_king", 57), ("void_devourer", 60),
        };

        public static int IndexOf(string boss) => All.ToList().FindIndex(g => g.Boss == boss);

        // The gate after the one passed (-1: none yet) whose boss is known, or -1 when none is left.
        public static int Next(int passed, Func<string, bool> known)
        {
            for (int i = Math.Max(0, passed + 1); i < All.Count; i++)
            {
                if (known == null || known(All[i].Boss)) return i;
            }
            return -1;
        }

        // The highest level before the gate (Leveling.MaxLevel with none left).
        public static int CapAt(int next) => next < 0 ? Leveling.MaxLevel : Math.Min(Leveling.MaxLevel, All[next].Level + GateMargin);

        // A character from before gates (character save format 24): every gate its level is past the cap of, and every
        // one whose boss it has felled.
        public static int PassedFor(int level, Func<string, bool> felled, Func<string, bool> known)
        {
            int passed = -1;
            for (int i = 0; i < All.Count; i++)
            {
                if (known != null && !known(All[i].Boss)) continue;
                if (level > CapAt(i) || felled != null && felled(All[i].Boss)) passed = i;
            }
            return passed;
        }

        // What the experience bar and the guide say at the cap: "봉인됨: 동굴 수호자를 쓰러뜨리면 풀림".
        public static string SealText(string bossName) => $"봉인됨: {bossName}{Object(bossName)} 쓰러뜨리면 풀림";

        // 을 after a closed syllable, 를 after an open one (or anything not Hangul).
        internal static string Object(string word)
        {
            char last = string.IsNullOrEmpty(word) ? ' ' : word[word.Length - 1];
            return last >= '\uAC00' && last <= '\uD7A3' && (last - 0xAC00) % 28 != 0 ? "을" : "를";
        }

        // The most that may be sealed at a cap: one level's worth.
        public static int SealLimit(int cap) => cap >= Leveling.MaxLevel ? 0 : Leveling.TotalFor(cap + 1) - Leveling.TotalFor(cap);
    }

    public sealed partial class World
    {
        // The bosses the world's sheet has, by id (WorldHost tells it); null: none known, so there are no gates.
        HashSet<string> _gateBosses;

        public void KnowBosses(IEnumerable<string> ids) => _gateBosses = ids == null ? null : new HashSet<string>(ids);

        bool GateKnown(string boss) => _gateBosses != null && _gateBosses.Contains(boss);

        // The next gate before the player (LevelGates.All index), or -1.
        public int NextGate(Player player) => _gateBosses == null ? -1 : LevelGates.Next(player.GatePassed, GateKnown);

        // The level the player cannot grow past now.
        public int LevelCap(Player player) => LevelGates.CapAt(NextGate(player));

        // The player passes the boss's gate (and every one before it); what was sealed comes in.
        public void PassGate(Player player, string boss)
        {
            int index = LevelGates.IndexOf(boss);
            if (index <= player.GatePassed) return;
            player.GatePassed = index;
            int held = player.SealedExperience;
            player.SealedExperience = 0;
            AddExperience(player, held);
        }

        // Every gate whose cap is under the level (for a test or a picture that sets a level, Playtest's xp).
        public void PassGatesTo(Player player, int level)
        {
            int passed = LevelGates.PassedFor(level, null, _gateBosses == null ? null : GateKnown);
            if (passed >= 0) PassGate(player, LevelGates.All[passed].Boss);
        }

        // A character save's gate (by its boss id; empty for none) or, from before gates, one worked out from its level
        // and the bosses it has felled.
        public void RestoreGate(Player player, string passed, int sealedExperience, bool fromBeforeGates)
        {
            player.GatePassed = fromBeforeGates
                ? LevelGates.PassedFor(player.Level, b => player.Records.TryGetValue((RecordKind.Boss, b), out int n) && n > 0, _gateBosses == null ? null : GateKnown)
                : LevelGates.IndexOf(passed ?? "");
            player.SealedExperience = Math.Clamp(sealedExperience, 0, LevelGates.SealLimit(LevelCap(player)));
        }
    }
}
