using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // The skills of everyday life (Docs/LifeSkills.md): everyone has all nine, each grows with what is done by hand,
    // never by machines; every level gives a little bonus and every 20th opens a passive (life_skills.csv,
    // life_passives.csv). The numbers are kept in saves, so a new skill goes at the end.
    public enum LifeSkill
    {
        Farming,
        Fishing,
        Mining,
        Cooking,
        Smithing,
        Machinery,
        Alchemy,
        Exploring,
        Puppetry,
    }

    public static class LifeSkills
    {
        public const int Count = 9;
        public const int MaxLevel = 100;
        // A passive opens at every multiple of this.
        public const int PassiveEvery = 20;
        // The most a chance comes to, and the most a cut (of essence, cooldown or recall time) takes away, percent.
        public const float MaxChance = 100;
        public const float MaxCut = 80;

        // Experience to have reached the level: 0, 10, 30, 60 … 1900 for 20, 49500 for 100.
        public static int TotalFor(int level)
        {
            int at = Math.Clamp(level, 1, MaxLevel);
            return 5 * (at - 1) * at;
        }

        public static int LevelOf(int experience)
        {
            int level = 1;
            while (level < MaxLevel && experience >= TotalFor(level + 1)) level++;
            return level;
        }

        // How far the experience is from its level to the next, 0..1 (1 at the top).
        public static float Progress(int experience)
        {
            int level = LevelOf(experience);
            if (level >= MaxLevel) return 1;
            int from = TotalFor(level), to = TotalFor(level + 1);
            return Math.Clamp((experience - from) / (float)(to - from), 0, 1);
        }

        // The name when the sheet has none for it.
        public static string Name(LifeSkill skill) => skill switch
        {
            LifeSkill.Farming => "농사",
            LifeSkill.Fishing => "낚시",
            LifeSkill.Mining => "채굴",
            LifeSkill.Cooking => "요리",
            LifeSkill.Smithing => "대장장이",
            LifeSkill.Machinery => "기계",
            LifeSkill.Alchemy => "연금술",
            LifeSkill.Exploring => "탐험",
            _ => "인형술",
        };

        // What the sum of an effect does to the number it changes: a chance or a raise as a fraction to add (capped),
        // a cut as a fraction to take away (capped).
        public static float ChanceOf(float percent) => Math.Clamp(percent, 0, MaxChance) / 100f;
        public static float CutOf(float percent) => Math.Clamp(percent, 0, MaxCut) / 100f;
    }

    public sealed partial class World
    {
        // The life skills' bonuses and passives; without the sheets (most tests) life gives experience and no bonus.
        public LifeSkillData LifeSheet { get; set; } = LifeSkillData.Empty;

        public static int LifeLevel(Player player, LifeSkill skill) => LifeSkills.LevelOf(player.LifeExperience[(int)skill]);

        // The sum of an effect for the player, percent (or seconds, for fish_hold): the level bonuses that are of it and
        // the passives open that are.
        public float LifeBonus(Player player, LifeEffect effect) => player == null ? 0 : LifeSheet.BonusOf(skill => LifeLevel(player, skill), effect);

        // Whether a chance of the effect comes up for the player.
        bool LifeChance(Player player, LifeEffect effect)
        {
            float chance = LifeSkills.ChanceOf(LifeBonus(player, effect));
            return chance > 0 && _random.Chance(chance);
        }

        // A count made bigger by an effect: the whole part always, the rest by chance (100 + 150% of 2 is 5).
        int LifeMore(Player player, LifeEffect effect, int count)
        {
            float more = count * LifeBonus(player, effect) / 100f;
            int whole = (int)more;
            return count + whole + (more - whole > 0 && _random.Chance(more - whole) ? 1 : 0);
        }

        // Adds experience to a life skill; a LifeLevel event when it reaches a new level (Amount: skill × 128 + level).
        internal void GainLifeExperience(Player player, LifeSkill skill, int amount)
        {
            if (player == null || amount <= 0) return;
            int before = LifeLevel(player, skill);
            player.LifeExperience[(int)skill] = (int)Math.Min(LifeSkills.TotalFor(LifeSkills.MaxLevel), (long)player.LifeExperience[(int)skill] + amount);
            player.LifeVersion++;
            int after = LifeLevel(player, skill);
            if (after <= before) return;
            _events.Add(new SimEvent(SimEventType.LifeLevel, player.Id, amount: (int)skill * 128 + after, position: player.Position));
            RefreshLifeBonuses(player);
        }

        // Puts back what a character save remembered.
        public void RestoreLifeExperience(Player player, IReadOnlyList<int> experience)
        {
            for (int i = 0; i < LifeSkills.Count && i < experience.Count; i++)
            {
                player.LifeExperience[i] = Math.Clamp(experience[i], 0, LifeSkills.TotalFor(LifeSkills.MaxLevel));
            }
            player.LifeVersion++;
            RefreshLifeBonuses(player);
        }

        // What the player keeps from the life skills between changes (the walking speed of exploring).
        internal void RefreshLifeBonuses(Player player)
        {
            player.LifeSpeedPercent = LifeBonus(player, LifeEffect.MoveSpeed);
        }

        // How much a wall is dug by one swing: 1, more with mining speed and the mining skill.
        internal float DigPowerOf(Player player) => DigPowerWith(player, LifeBonus(player, LifeEffect.DigSpeed));

        // The same with the mining skill's speed given (percent); a bot reckons without it.
        internal static float DigPowerWith(Player player, float lifePercent = 0) =>
            (100 + player.Stats.MiningSpeed) / 100f * (100 + lifePercent) / 100f;

        // What an essence cost comes to after the smith's cut, at least 1 when it was any.
        internal int RefineCost(Player player, int cost) => Discounted(cost, LifeBonus(player, LifeEffect.RefineDiscount));

        // The most of an effect among the players in the world, for what has no owner (turrets).
        internal float BestLifeEffect(LifeEffect effect) => _players.Count == 0 ? 0 : _players.Max(p => LifeBonus(p, effect));
    }
}
