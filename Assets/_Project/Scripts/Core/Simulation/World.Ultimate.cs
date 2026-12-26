using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // What a finisher may do that no other attack may (Docs/BossUltimate.md): strike more than once, each part of it a
    // blow of its own, and fall back on the boss itself when it has struck nobody. The marks are the sheet's
    // (boss_beats.csv); here is only what the sheet cannot say. A boss tells of its own in a file of its own
    // (World.<Boss>.cs) through its line below and nothing here is touched for it, so that all of them can be made side
    // by side: a line nobody has filled in costs nothing.
    public sealed partial class World
    {
        static partial void BlackKnightUltimates(UltimateBook book);
        static partial void SilkMotherUltimates(UltimateBook book);
        static partial void VoidLordUltimates(UltimateBook book);
        static partial void ShrineSamuraiUltimates(UltimateBook book);
        static partial void VeinEaterUltimates(UltimateBook book);
        static partial void LavaTitanUltimates(UltimateBook book);
        static partial void CrownWraithUltimates(UltimateBook book);
        static partial void TideSerpentUltimates(UltimateBook book);
        static partial void MadGeneralUltimates(UltimateBook book);
        static partial void CrystalQueenUltimates(UltimateBook book);
        static partial void AntlionUltimates(UltimateBook book);
        static partial void CaveWardenUltimates(UltimateBook book);
        static partial void GateTwinsUltimates(UltimateBook book);
        static partial void RoyalColossusUltimates(UltimateBook book);
        static partial void PlagueMarshalUltimates(UltimateBook book);
        static partial void VoidDevourerUltimates(UltimateBook book);
        static partial void FallenApostleUltimates(UltimateBook book);
        static partial void OldDemonKingUltimates(UltimateBook book);
        static partial void HeroKyleUltimates(UltimateBook book);
        static partial void RedDragonUltimates(UltimateBook book);
        static partial void BlackHydraUltimates(UltimateBook book);

        internal sealed class UltimateRule
        {
            // The beat with which it is over; once the last mark of it has fallen it is judged.
            public string Last;
            // Beats whose first run begins a blow of its own: struck by what came before, one is struck by it all the same.
            public string[] Anew = Array.Empty<string>();
            // How long the boss is down when it is broken (BossState.Stun, struck for StunTakenShare). 0: it is not.
            public float DownSeconds;
            // Whether it is broken, of how many it struck and how many were there. No more than half of them, if not said.
            public Func<World, Boss, int, int, bool> Broken;
        }

        internal sealed class UltimateBook
        {
            internal readonly Dictionary<(string Boss, string Attack), UltimateRule> Rules = new Dictionary<(string, string), UltimateRule>();

            public void Add(string boss, string attack, UltimateRule rule) => Rules[(boss, attack)] = rule;
        }

        internal static readonly UltimateBook Ultimates = AllUltimates();

        static UltimateBook AllUltimates()
        {
            var book = new UltimateBook();
            BlackKnightUltimates(book);
            SilkMotherUltimates(book);
            VoidLordUltimates(book);
            ShrineSamuraiUltimates(book);
            VeinEaterUltimates(book);
            LavaTitanUltimates(book);
            CrownWraithUltimates(book);
            TideSerpentUltimates(book);
            MadGeneralUltimates(book);
            CrystalQueenUltimates(book);
            AntlionUltimates(book);
            CaveWardenUltimates(book);
            GateTwinsUltimates(book);
            RoyalColossusUltimates(book);
            PlagueMarshalUltimates(book);
            VoidDevourerUltimates(book);
            FallenApostleUltimates(book);
            OldDemonKingUltimates(book);
            HeroKyleUltimates(book);
            RedDragonUltimates(book);
            BlackHydraUltimates(book);
            return book;
        }

        internal static UltimateRule UltimateOf(string boss, string attack) => Ultimates.Rules.TryGetValue((boss, attack), out var rule) ? rule : null;

        // The one under way: its marks so far, and when the last mark of its last beat falls.
        internal sealed class UltimateRun
        {
            public BossAttack Attack;
            public UltimateRule Rule;
            public readonly List<Hazard> Marks = new List<Hazard>();
            public long Ends;
        }

        // Before a beat is laid: whether it is a blow of its own.
        static void UltimateBlow(Boss boss, BeatScore score, BossBeat beat, int run)
        {
            if (run != 0 || !(UltimateOf(boss.Definition.Id, score.Attack.Id) is UltimateRule rule) || Array.IndexOf(rule.Anew, beat.Id) < 0) return;
            score.Group = 0;
            score.Struck.Clear();
        }

        static void KeepUltimate(Boss boss, BeatScore score, BossBeat beat, Hazard hazard)
        {
            if (!(UltimateOf(boss.Definition.Id, score.Attack.Id) is UltimateRule rule)) return;
            if (boss.Ultimate?.Attack != score.Attack) boss.Ultimate = new UltimateRun { Attack = score.Attack, Rule = rule };
            boss.Ultimate.Marks.Add(hazard);
            if (beat.Id == rule.Last) boss.Ultimate.Ends = Math.Max(boss.Ultimate.Ends, hazard.ResolveTick);
        }

        // Once a tick. Broken off (felled, a new phase) there is nothing to judge.
        void JudgeUltimate(Boss boss, List<Player> fighters)
        {
            if (!(boss.Ultimate is UltimateRun run)) return;
            if (boss.Attack != run.Attack || boss.State != BossState.Recover && boss.State != BossState.Telegraph)
            {
                boss.Ultimate = null;
                return;
            }
            if (run.Ends == 0 || Tick <= run.Ends) return;
            boss.Ultimate = null;
            if (run.Rule.DownSeconds <= 0) return;
            var struck = new HashSet<int>(run.Marks.SelectMany(h => h.Struck));
            int party = struck.Union(fighters.Select(p => p.Id)).Count();
            if (!(run.Rule.Broken?.Invoke(this, boss, struck.Count, party) ?? struck.Count <= party / 2)) return;
            ForceStun(boss);
            if (boss.State == BossState.Stun) boss.StateTicks = Ticks(run.Rule.DownSeconds);
        }
    }
}
