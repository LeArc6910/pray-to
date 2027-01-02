using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // Character levels (Docs/Loot.md, 레벨과 착용 레벨): experience from monsters and bosses, more health and damage
    // each level with a jump at every tenth (the level the next tier of gear is worn at, Docs/Bosses.md 계단식 성장),
    // and gear that asks for a level before it can be worn.
    public static class Leveling
    {
        public const int MaxLevel = 60; // 50 until 2026-12-01 (Docs/LevelCap60.md LC1)
        // Maximum health each level past the first adds.
        public const int HealthPerLevel = 3;
        // Percent more damage (basic attacks, skills and summons alike) each level past the first adds.
        public const int DamagePerLevel = 1;
        // A step: every StepLevels levels (10, 20, ... 60: where the next tier of gear opens) the character
        // jumps by this much health and percent damage on top, as much as ten ordinary levels.
        public const int StepLevels = 10;
        public const int StepHealth = 30;
        public const int StepDamage = 10;

        // How many steps the level has climbed: 0 below level 10, 6 at the top.
        public static int StepsAt(int level) => Math.Clamp(level, 1, MaxLevel) / StepLevels;

        // What the level alone adds: maximum health, and percent more damage.
        public static int HealthAt(int level) => (Math.Clamp(level, 1, MaxLevel) - 1) * HealthPerLevel + StepsAt(level) * StepHealth;

        public static int DamageAt(int level) => (Math.Clamp(level, 1, MaxLevel) - 1) * DamagePerLevel + StepsAt(level) * StepDamage;

        // The levels a class's own growth is written at (ClassDefinition.LevelDamage): where the four stages of the balance
        // sheet are measured (Docs/BalanceCheck.md 20).
        public static readonly int[] ClassStages = { 10, 25, 45, MaxLevel };

        // The least and the most a class's step may add, in percent (the common one is StepDamage): a step is always felt,
        // and no stretch of levels holds most of what the class grows by.
        public const int LeastClassStep = 3;
        public const int MostClassStep = 25;

        // The damage these classes get from the level, in percent. Every level adds what it adds to everyone: classes
        // differ only in how big their steps are (every tenth level), so no level is an empty one. Two classes take the
        // middle of theirs.
        public static int DamageAt(int level, IReadOnlyCollection<ClassDefinition> classes) =>
            classes == null || classes.Count == 0 ? DamageAt(level) : (int)Math.Round(classes.Average(c => GrownAt(level, c.LevelDamage)) - 100, MidpointRounding.AwayFromZero);

        // The whole of the damage at the level, in percent of level 1's.
        internal static double GrownAt(int level, IReadOnlyList<int> stages)
        {
            level = Math.Clamp(level, 1, MaxLevel);
            if (stages.Count == 0) return 100 + DamageAt(level);
            double grown = 100 + (level - 1) * DamagePerLevel;
            for (int i = 0, from = 1; i < ClassStages.Length && from < level; from = ClassStages[i++])
                grown += ClassStep(stages, i) * (StepsAt(Math.Min(level, ClassStages[i])) - StepsAt(from));
            return grown;
        }

        // What each step on the way to the stage adds: what is left of the class's growth once every level has its own.
        internal static double ClassStep(IReadOnlyList<int> stages, int i)
        {
            int from = i == 0 ? 1 : ClassStages[i - 1], to = ClassStages[i];
            double At(int k) => k < 0 ? 100 : (100 + DamageAt(ClassStages[k])) * stages[k] / 100.0;
            return (At(i) - At(i - 1) - (to - from) * DamagePerLevel) / (StepsAt(to) - StepsAt(from));
        }

        // One line for the character page: what the level has added so far and where the next step is.
        public static string Summary(int level, IReadOnlyCollection<ClassDefinition> classes = null)
        {
            string so = $"레벨 성장 생명력 +{HealthAt(level)} · 피해 +{DamageAt(level, classes)}%";
            int next = NextStep(level);
            return next > 0 ? $"{so} · 다음 계단 Lv {next}" : so;
        }

        // The level the next step comes at, or 0 past the last.
        public static int NextStep(int level) => StepsAt(level) * StepLevels + StepLevels <= MaxLevel ? StepsAt(level) * StepLevels + StepLevels : 0;
        // Players this far from a monster when it dies share in its experience, each getting all of it.
        public const float ShareRange = 16;
        // Experience it takes from nothing to reach the level: 14 × (level − 1)².
        public static int TotalFor(int level) => 14 * (Math.Clamp(level, 1, MaxLevel) - 1) * (Math.Clamp(level, 1, MaxLevel) - 1);

        public static int LevelFor(int experience)
        {
            int level = 1;
            while (level < MaxLevel && experience >= TotalFor(level + 1)) level++;
            return level;
        }

        // How far through the level the experience is, 0 to 1 (1 at the top level).
        public static float Progress(int experience)
        {
            int level = LevelFor(experience);
            if (level >= MaxLevel) return 1;
            int from = TotalFor(level);
            return (experience - from) / (float)(TotalFor(level + 1) - from);
        }

        // A monster's worth at its own level (its sheet's and the zone's, Docs/LevelCurve.md XP1, 2026-11-30): no
        // longer the level the world drops loot at (World.ProgressLevel), which made every slime worth a boss's tier.
        public static int ForMonster(int level) => 3 * level + 6;

        // Level gap (XP1): a monster more than GapGrace levels under the player gives GapLowerPercent less for each
        // level further (down to GapFloorPercent of its worth); one over them gives GapHigherPercent more each level
        // (up to GapCeilingPercent more). Each player in reach by their own level.
        public const int GapGrace = 3;
        public const int GapLowerPercent = 20;
        public const int GapFloorPercent = 10;
        public const int GapHigherPercent = 10;
        public const int GapCeilingPercent = 50;

        public static int GapPercent(int monsterLevel, int playerLevel)
        {
            int gap = monsterLevel - playerLevel;
            if (gap > 0) return 100 + Math.Min(GapCeilingPercent, gap * GapHigherPercent);
            if (gap >= -GapGrace) return 100;
            return Math.Max(GapFloorPercent, 100 - (-gap - GapGrace) * GapLowerPercent);
        }

        public static int ForGap(int amount, int monsterLevel, int playerLevel) =>
            amount <= 0 ? 0 : Math.Max(1, (int)Math.Round(amount * GapPercent(monsterLevel, playerLevel) / 100.0));

        // A boss's worth to each fighter. The bosses before the rifts open (Docs/LevelCurve.md XP3a, 2026-11-30: the
        // warden, the antlion and the queen, level EarlyBossLevel and under) give half a level at their own level, at
        // least EarlyBossFloor: the guide's goals and the first chapter carry the climb to the antlion, the rifts the
        // climb after it. The later ones keep 30 × drop_level until the rifts' numbers are set (Docs/LevelCurve.md 11).
        public const int EarlyBossLevel = 12;
        public const int EarlyBossFloor = 150;

        public static int ForBoss(BossDefinition boss) => boss.Level <= EarlyBossLevel
            ? Math.Max(EarlyBossFloor, (TotalFor(boss.Level + 1) - TotalFor(boss.Level)) / 2)
            : 30 * boss.DropLevel;

        // The level a character from before levels starts at: enough to wear everything they carry.
        public static int StartFor(Equipment equipment, Inventory bag) =>
            equipment.Items.Concat(bag.Items).Select(i => i.Base.RequiredLevel).DefaultIfEmpty(1).Max();
    }

    public sealed partial class World
    {
        // Everyone alive near where the monster fell gets its experience.
        void ExperienceFrom(Enemy enemy)
        {
            int level = enemy.Definition.Level + enemy.ZoneLevels;
            int amount = Leveling.ForMonster(level);
            // One of a pack gives its share (monsters.csv reward, World.RewardShare), never less than 1.
            float share = RewardShare(enemy);
            if (share < 1) amount = Math.Max(1, (int)MathF.Round(amount * share));
            // An elite gives several times its kind's (World.EliteExperience).
            amount *= EliteExperience(enemy);
            // A dungeon's monsters give its share (dungeons.csv experience, B1c): the rest of a run's worth is its chest.
            if (Map.InPocket(enemy.Position) && DungeonAt(enemy.Position)?.Definition is DungeonDefinition dungeon && dungeon.Experience != 100)
                amount = Math.Max(1, amount * dungeon.Experience / 100);
            // A dungeon room's pack made for a party gives each more (B5a, World.DungeonParty).
            if (PackOf(enemy) is Pack pack && pack.Players > 1) amount = (int)MathF.Round(amount * DungeonParty(DungeonExperiencePerPlayer, pack.Players));
            if (FullMoonNight) amount = amount * FullMoonExperiencePercent / 100;
            // A rift defense's wave gives more for each stage (World.RiftDefense.cs).
            amount = RiftExperience(enemy, amount);
            foreach (var player in _players)
            {
                if (!player.IsDead && Vec2.Distance(player.Position, enemy.Position) <= Leveling.ShareRange)
                    GainExperience(player, Leveling.ForGap(amount, level, player.Level));
            }
        }

        void ExperienceFrom(Boss boss, System.Collections.Generic.IEnumerable<Player> fighters)
        {
            foreach (var player in fighters)
            {
                // Felling a gate's boss together passes it there and then (XP2), before the boss's own experience.
                PassGate(player, boss.Definition.Id);
                GainExperience(player, Leveling.ForBoss(boss.Definition));
            }
        }

        // Adds experience; each level gained makes a LevelUp event (Amount: the new level) and a little more health.
        public void GainExperience(Player player, int amount)
        {
            if (amount <= 0) return;
            // Rested at a camp (World.Pois.cs): a tenth more, at least one.
            if (player.RestedTicks > 0) amount += Math.Max(1, amount * RestedExperiencePercent / 100);
            FeedPet(player, amount);
            AddExperience(player, amount);
        }

        // Up to the level cap (World.LevelCap: the next boss gate's, XP2); past it sealed up to one level's worth.
        void AddExperience(Player player, int amount)
        {
            if (amount <= 0) return;
            int cap = LevelCap(player);
            int top = Leveling.TotalFor(cap);
            if (cap < Leveling.MaxLevel && player.Experience + amount > top)
            {
                int over = player.Experience + amount - Math.Max(top, player.Experience);
                player.SealedExperience = Math.Min(LevelGates.SealLimit(cap), player.SealedExperience + over);
                amount -= over;
                if (amount <= 0) return;
            }
            int before = player.Level;
            player.Experience = Math.Min(player.Experience + amount, Leveling.TotalFor(Leveling.MaxLevel));
            if (player.Level == before) return;
            player.RefreshStats();
            for (int level = before + 1; level <= player.Level; level++)
            {
                _events.Add(new SimEvent(SimEventType.LevelUp, player.Id, amount: level));
            }
        }
    }
}
